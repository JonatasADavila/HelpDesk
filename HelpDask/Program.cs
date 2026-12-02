using HelpDask.Data;
using HelpDask.Security;
using HelpDask.Services;
using HelpDask.Hubs;
using HelpDask.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace HelpDask
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddRazorPages();
            builder.Services.AddControllers();
            builder.Services.AddSignalR();
            builder.Services.AddDbContext<HelpDaskContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("HelpDeskPostgresConnection")
        ?? throw new InvalidOperationException(
            "A conexão HelpDeskPostgresConnection não foi configurada.")));

            builder.Services
    .AddIdentity<Usuario, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 12;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<HelpDaskContext>()
    .AddDefaultTokenProviders();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(
                    PoliticasAcesso.CriarChamados,
                    politica =>
                    {
                        politica.RequireAuthenticatedUser();

                        politica.RequireAssertion(contexto =>
                            !contexto.User.IsInRole(PerfisAcesso.Principal)
                            && (
                                contexto.User.IsInRole(PerfisAcesso.Administrador)
                                || contexto.User.IsInRole(PerfisAcesso.Funcionario)
                            ));
                    });
            });

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "HelpDask.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;

                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;

                options.Events.OnValidatePrincipal = async contexto =>
                {
                    await SecurityStampValidator.ValidatePrincipalAsync(contexto);

                    var principal = contexto.Principal;
                    if (principal is null) return;

                    var servicos = contexto.HttpContext.RequestServices;
                    var usuarios = servicos.GetRequiredService<UserManager<Usuario>>();
                    var banco = servicos.GetRequiredService<HelpDaskContext>();
                    var opcoes = usuarios.Options.ClaimsIdentity;

                    var id = principal.FindFirst(opcoes.UserIdClaimType)?.Value;
                    var carimbo = principal.FindFirst(opcoes.SecurityStampClaimType)?.Value;

                    var sessaoValida =
                        !string.IsNullOrEmpty(id) &&
                        !string.IsNullOrEmpty(carimbo) &&
                        await banco.Users.AsNoTracking().AnyAsync(
                            usuario => usuario.Id == id
                                && usuario.Ativa
                                && usuario.SecurityStamp == carimbo,
                            contexto.HttpContext.RequestAborted);

                    if (!sessaoValida)
                    {
                        contexto.RejectPrincipal();
                        await contexto.HttpContext.SignOutAsync(
                            IdentityConstants.ApplicationScheme);
                    }
                };

                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode =
                        StatusCodes.Status401Unauthorized;

                    return Task.CompletedTask;
                };

                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode =
                        StatusCodes.Status403Forbidden;

                    return Task.CompletedTask;
                };
            });

            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-TOKEN";

                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
            });

            builder.Services.AddScoped<CriacaoChamadoService>();
            builder.Services.AddSingleton<ArmazenamentoAnexos>();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                await InicializadorIdentity.ExecutarAsync(app.Services);
                await InicializadorContaPrincipal.ExecutarAsync(app.Services);
                await InicializadorContasTeste.ExecutarAsync(app.Services);
            }
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapRazorPages()
                   .WithStaticAssets();

            app.MapHub<ConversasHub>("/api/chamados/tempo-real", options =>
            {
                options.CloseOnAuthenticationExpiration = true;
            });

            app.MapControllers();

            app.Run();
        }
    }
}

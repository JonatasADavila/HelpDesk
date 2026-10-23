using Microsoft.AspNetCore.Identity;

namespace HelpDask.Security
{
    public static class InicializadorIdentity
    {
        public static async Task ExecutarAsync(
            IServiceProvider services)
        {
            await using var escopo = services.CreateAsyncScope();

            var gerenciadorPerfis = escopo.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            string[] perfis =
            {
                PerfisAcesso.Principal,
                PerfisAcesso.Administrador,
                PerfisAcesso.Funcionario
            };

            foreach (var perfil in perfis)
            {
                if (await gerenciadorPerfis.RoleExistsAsync(perfil))
                {
                    continue;
                }

                var resultado = await gerenciadorPerfis.CreateAsync(
                    new IdentityRole(perfil));

                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Não foi possível criar o perfil {perfil}.");
                }
            }
        }
    }
}
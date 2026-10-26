using HelpDask.Data;
using HelpDask.Models;
using Microsoft.AspNetCore.Identity;

namespace HelpDask.Security
{
    public static class InicializadorContaPrincipal
    {
        public static async Task ExecutarAsync(
            IServiceProvider services)
        {
            await using var escopo = services.CreateAsyncScope();

            var usuarios = escopo.ServiceProvider
                .GetRequiredService<UserManager<Usuario>>();

            var configuracao = escopo.ServiceProvider
                .GetRequiredService<IConfiguration>();

            var banco = escopo.ServiceProvider
                .GetRequiredService<HelpDaskContext>();

            var principal = await usuarios.GetUsersInRoleAsync(
                PerfisAcesso.Principal);

            if (principal.Count > 0)
            {
                return;
            }

            var nome = configuracao["ContaPrincipal:NomeCompleto"];
            var email = configuracao["ContaPrincipal:Email"];
            var senha = configuracao["ContaPrincipal:Senha"];

            if(string.IsNullOrWhiteSpace(nome)
               || string.IsNullOrWhiteSpace(email) 
               || string.IsNullOrWhiteSpace(senha))
            {
                throw new InvalidOperationException(
                    "Preencha os dados de ContaPrincipal no UserSecrets.");
            }

            var existente = await usuarios.FindByEmailAsync(email.Trim());

            if (existente is not null)
            {
                throw new InvalidOperationException(
                      "O e-mail configurado já pertence a uma conta. "
                    + "A inicialização não concedeu acesso principal.");
            }

            await using var transacao = 
                await banco.Database.BeginTransactionAsync();

            var usuario = new Usuario
            {
                NomeCompleto = nome.Trim(),
                UserName = email.Trim(),
                Email = email.Trim(),
            };

            var criacao = await usuarios.CreateAsync(usuario, senha);

            if (!criacao.Succeeded)
            {
                var erros = string.Join(
                    ";", criacao.Errors.Select(erro => erro.Description));

                throw new InvalidOperationException(
                    $"Não foi possível criar a conta principal: {erros}");
            }

            var associacao = await usuarios.AddToRoleAsync(
                usuario,
                PerfisAcesso.Principal);

            if(!associacao.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Não foi possível associar a conta ao perfil principal.");
            }

            await transacao.CommitAsync();
        }
    }
}

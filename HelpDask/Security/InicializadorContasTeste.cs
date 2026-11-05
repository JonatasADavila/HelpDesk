using HelpDask.Data;
using HelpDask.Models;
using Microsoft.AspNetCore.Identity;

namespace HelpDask.Security
{
    public static class InicializadorContasTeste
    {
        public static async Task ExecutarAsync(
            IServiceProvider services)
        {
            await using var escopo = services.CreateAsyncScope();

            var ambiente = escopo.ServiceProvider
                .GetRequiredService<IHostEnvironment>();

            if (!ambiente.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Contas de teste são permitidas apenas em desenvolvimento.");
            }

            var configuracao = escopo.ServiceProvider
                .GetRequiredService<IConfiguration>();

            var usuarios = escopo.ServiceProvider
                .GetRequiredService<UserManager<Usuario>>();

            var banco = escopo.ServiceProvider
                .GetRequiredService<HelpDaskContext>();

            var contas = configuracao
                .GetSection("ContasTeste")
                .GetChildren()
                .ToArray();

            if (contas.Length != 2)
            {
                throw new InvalidOperationException(
                    "Configure as duas ContasTeste no UserSecrets.");
            }

            var contasComPerfil = contas
                .Select(conta => (
                    Configuracao:conta,
                    Perfil: PerfisAcesso.Funcionario))
                .ToList();

            var contaAdministrativa = configuracao
                                .GetSection("ContaAdministrativaTeste");

            if(contaAdministrativa.Exists())
            {
                contasComPerfil.Add((
                    Configuracao: contaAdministrativa,
                    Perfil: PerfisAcesso.Administrador));
            }

            foreach (var item in contasComPerfil)
            {
                var conta = item.Configuracao;
                var perfilEsperado = item.Perfil;
                var nome = conta["NomeCompleto"];
                var email = conta["Email"];
                var senha = conta["Senha"];

                if (String.IsNullOrWhiteSpace(nome)
                    || string.IsNullOrWhiteSpace(email)
                    || string.IsNullOrWhiteSpace(senha))
                {
                    throw new InvalidOperationException(
                        "Preencha nome, e-mail e senha das contas de teste");
                }

                var existente = await usuarios.FindByEmailAsync(
                    email.Trim());

                if (existente is not null)
                {
                    var perfis = await usuarios.GetRolesAsync(existente);

                    if (perfis.Count != 1
                        || !perfis.Contains(perfilEsperado))
                    {
                        throw new InvalidCastException(
                            "Uma conta de teste existente possui perfis inesperados.");
                    }

                    continue;

                }

                await using var transacao =
                    await banco.Database.BeginTransactionAsync();

                var usuario = new Usuario
                {
                    NomeCompleto = nome.Trim(),
                    UserName = email.Trim(),
                    Email = email.Trim()
                };

                var criacao = await usuarios.CreateAsync(usuario, senha);
                ExigirSucesso(criacao);

                var associacao = await usuarios.AddToRoleAsync(
                    usuario,
                    perfilEsperado);

                ExigirSucesso(associacao);

                await transacao.CommitAsync();
            }
        }

        private static void ExigirSucesso(IdentityResult resultado)
        {
            if (resultado.Succeeded)
            {
                return;
            }

            var erros = string.Join(
                "; ",
                resultado.Errors.Select(erro => erro.Description));

            throw new InvalidOperationException(
                $"Não foi possível preparar uma conta de teste: {erros}");
        }
    }
}

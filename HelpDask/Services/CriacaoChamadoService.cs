using HelpDask.Data;
using HelpDask.Models;
using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Services
{
    public class CriacaoChamadoService
    {
        private readonly IServiceScopeFactory _escopos;

        public CriacaoChamadoService(IServiceScopeFactory escopos)
        {
            _escopos = escopos;
        }

        public async Task<Chamado> CriarAsync(
            string solicitanteId,
            string titulo,
            string descricao,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(solicitanteId))
            {
                throw new ArgumentException(
                    "O solicitante é obrigatório.",
                    nameof(solicitanteId));
            }

            Exception? ultimaFalha = null;

            for (int tentativa = 1; tentativa <= 5; tentativa++)
            {
                try
                {
                    await using var escopo =
                        _escopos.CreateAsyncScope();

                    var banco = escopo.ServiceProvider
                        .GetRequiredService<HelpDaskContext>();

                    var solicitante = await banco.Users
                        .Where(usuario => usuario.Id == solicitanteId)
                        .Select(usuario => new
                        {
                            usuario.SetorId,
                            usuario.NomeCompleto
                        })
                        .SingleOrDefaultAsync(cancellationToken);

                    if(solicitante is null)
                    {
                        throw new InvalidOperationException(
                            "O solicitante do chamado não foi encontrado.");
                    }

                    var contador = await banco.ContadoresChamados
                        .SingleOrDefaultAsync(
                            item => item.SolicitanteId == solicitanteId,
                            cancellationToken);

                    if (contador is null)
                    {
                        contador = new ContadorChamados
                        {
                            SolicitanteId = solicitanteId
                        };

                        banco.ContadoresChamados.Add(contador);
                    }

                    contador.UltimoNumero =
                        checked(contador.UltimoNumero + 1);

                    contador.Versao = Guid.NewGuid();

                    var instante = DateTimeOffset.UtcNow;
                    var chamado = new Chamado
                    {
                        SolicitanteId = solicitanteId,
                        SetorId = solicitante.SetorId,
                        NumeroPessoal = contador.UltimoNumero,
                        Titulo = titulo.Trim(),
                        Descricao = descricao.Trim(),
                        DataAbertura = instante,
                        Situacao = SituacaoChamado.Aberto
                    };

                    banco.Chamados.Add(chamado);

                    banco.HistoricosChamados.Add(new HistoricoChamado
                    {
                        Chamado = chamado,
                        AutorId = solicitanteId,
                        AutorNome = string.IsNullOrWhiteSpace(solicitante.NomeCompleto)
                            ? "Usuário"
                            : solicitante.NomeCompleto.Trim(),
                        Tipo = TipoEventoChamado.Abertura,
                        NovaSituacao = chamado.Situacao,
                        DataRegistro = instante
                    });

                    await banco.SaveChangesAsync(cancellationToken);

                    return chamado;
                }
                catch (Exception falha) when (EhDisputaDeGravacao(falha))
                {
                    ultimaFalha = falha;
                }

                await Task.Delay(
                    tentativa * 50,
                    cancellationToken);
            }

            throw new DbUpdateConcurrencyException(
                "Não foi possível concluir a numeração após novas tentativas.",
                ultimaFalha);
        }

        private static bool EhDisputaDeGravacao(Exception falha)
        {
            if (falha is DbUpdateConcurrencyException)
            {
                return true;
            }

            var erroPostgres = falha as PostgresException
                ?? falha.InnerException as PostgresException;

            if (erroPostgres is null)
            {
                return false;
            }

            if (erroPostgres.SqlState is
                PostgresErrorCodes.DeadlockDetected or
                PostgresErrorCodes.SerializationFailure)
            {
                return true;
            }

            return erroPostgres.SqlState == PostgresErrorCodes.UniqueViolation
                && erroPostgres.ConstraintName is
                    "PK_ContadoresChamados" or
                    "IX_Chamados_SolicitanteId_NumeroPessoal";
        }
    }
}
using HelpDask.Data;
using HelpDask.Models;
using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Services
{
    public class CriacaoChamadoService
    {
        private readonly IServiceScopeFactory _escopos;
        private readonly ArmazenamentoAnexos _armazenamentoAnexos;
        private readonly ILogger<CriacaoChamadoService> _logger;

        public CriacaoChamadoService(
            IServiceScopeFactory escopos,
            ArmazenamentoAnexos armazenamentoAnexos,
            ILogger<CriacaoChamadoService> logger)
        {
            _escopos = escopos;
            _armazenamentoAnexos = armazenamentoAnexos;
            _logger = logger;
        }

        public async Task<Chamado?> CriarAsync(
            string solicitanteId,
            string titulo,
            string descricao,
            int categoriaId,
            CancellationToken cancellationToken = default,
            IReadOnlyList<AnexoPreparado>? anexos = null)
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

                    if (!await banco.CategoriasChamados.AnyAsync(
                        categoria => categoria.Id == categoriaId, cancellationToken))
                    {
                        return null;
                    }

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
                        CategoriaId = categoriaId,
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

                    if (anexos is { Count: > 0})
                    {
                        await SalvarComAnexosAsync(
                            banco, chamado, anexos, cancellationToken);
                    }
                    else
                    {
                        await banco.SaveChangesAsync(cancellationToken);
                    }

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

        private async Task SalvarComAnexosAsync(
            HelpDaskContext banco,
            Chamado chamado,
            IReadOnlyList<AnexoPreparado> anexos,
            CancellationToken cancellationToken)
        {
            await using var transacao =
                await banco.Database.BeginTransactionAsync(cancellationToken);

            var arquivosSalvos = new List<Guid>();
            var tentouConfirmar = false;

            try
            {
                for (var ordem = 0; ordem < anexos.Count; ordem++)
                {
                    var arquivo = anexos[ordem];

                    var anexo = new AnexoChamado
                    {
                        NomeOriginal = arquivo.NomeOriginal,
                        TipoConteudo = arquivo.TipoConteudo,
                        TamanhoBytes = arquivo.Conteudo.LongLength,
                        Sha256 = arquivo.Sha256,
                        Ordem = ordem
                    };

                    await _armazenamentoAnexos.SalvarAsync(
                        anexo.Id, arquivo.Conteudo, cancellationToken);

                    arquivosSalvos.Add(anexo.Id);
                    chamado.Anexos.Add(anexo);
                }

                await banco.SaveChangesAsync(cancellationToken);
                tentouConfirmar = true;
                await transacao.CommitAsync(cancellationToken);
            }
            catch
            {
                if (!tentouConfirmar)
                {
                    foreach (var id in arquivosSalvos)
                    {
                        try
                        {
                            _armazenamentoAnexos.Excluir(id);
                        }
                        catch (Exception falha) when (
                            falha is IOException or UnauthorizedAccessException)
                        {
                            _logger.LogWarning(
                                falha, "Não foi possível remover o anexo {AnexoId}.", id);
                        }
                    }
                }

                throw;
            }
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
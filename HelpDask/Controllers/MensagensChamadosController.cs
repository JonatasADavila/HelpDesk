using System.Runtime.InteropServices;
using System.Security.Claims;
using HelpDask.Contracts;
using HelpDask.Data;
using HelpDask.Models;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HelpDask.Hubs;
using Microsoft.AspNetCore.SignalR;
using HelpDask.Services;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/chamados/{id:int}/mensagens")]
    [Authorize(Roles =
        PerfisAcesso.Principal + "," +
        PerfisAcesso.Administrador + "," +
        PerfisAcesso.Funcionario)]
    public class MensagensChamadosController : ControllerBase
    {
        private readonly HelpDaskContext _context;
        private readonly IHubContext<ConversasHub> _conversas;
        private readonly ILogger<MensagensChamadosController> _logger;
        private readonly ArmazenamentoAnexos _armazenamentoAnexos;

        public MensagensChamadosController(
            HelpDaskContext context,
            IHubContext<ConversasHub> conversas,
            ILogger<MensagensChamadosController> logger,
            ArmazenamentoAnexos armazenamentoAnexos)
        {
            _context = context;
            _conversas = conversas;
            _logger = logger;
            _armazenamentoAnexos = armazenamentoAnexos;
        }

        private async Task AvisarConversaAsync(
            MensagemChamado mensagem,
            string? solicitanteId)
        {
            try
            {
                var grupo = mensagem.NotaInterna
                    ? ConversasHub.GrupoInterno(mensagem.ChamadoId)
                    : ConversasHub.GrupoPublico(mensagem.ChamadoId);

            await _conversas.Clients.Group(grupo).SendAsync(
                "ConversaAtualizada",
                mensagem.ChamadoId);

                await _conversas.Clients
                        .Group(ConversasHub.GrupoListaAdministradores)
                        .SendAsync("ListaChamadosAtualizada");

                if (!mensagem.NotaInterna && !string.IsNullOrWhiteSpace(solicitanteId))
                {
                    await _conversas.Clients
                        .User(solicitanteId)
                        .SendAsync("ListaChamadosAtualizada");
                }
            }
            catch (Exception falha)
            {
                _logger.LogWarning(
                    falha,
                    "A mensagem {MensagemId} foi salva, mas o aviso do chamado {ChamadoId} falhou",
                    mensagem.Id,
                    mensagem.ChamadoId);
            }
        }

        private bool EhAdministrador()
        {
            return User.IsInRole(PerfisAcesso.Principal)
                || User.IsInRole(PerfisAcesso.Administrador);
        }

        private bool PodeEnviar(Chamado chamado, string usuarioId)
        {
            return chamado.Situacao != SituacaoChamado.Fechado
                && (chamado.SolicitanteId == usuarioId
                    || (EhAdministrador()
                        && chamado.ResponsavelId == usuarioId));
        }

        private bool PodeEnviarNotaInterna(Chamado chamado, string usuarioId)
        {
            return EhAdministrador()
                && chamado.ResponsavelId == usuarioId
                && chamado.Situacao != SituacaoChamado.Fechado;
        }

        private static object ExibirMensagem(
            MensagemChamado mensagem, string usuarioId)
        {
            return new
            {
                mensagem.Id,
                mensagem.AutorNome,
                mensagem.Conteudo,
                mensagem.DataEnvio,
                mensagem.NotaInterna,
                MinhaMensagem = mensagem.AutorId == usuarioId,
                Anexos = mensagem.Anexos
                    .OrderBy(anexo => anexo.Ordem)
                    .Select(anexo => new
                    {
                        anexo.Id,
                        anexo.NomeOriginal,
                        anexo.TipoConteudo,
                        anexo.TamanhoBytes
                    }) .ToArray()
            };
        }

        [HttpPost("leitura")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarLeitura(
         int id,
         [FromBody] RegistrarLeituraChamadoRequest dados,
         [FromQuery] bool meus = false)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return Unauthorized();

            if (User.IsInRole(PerfisAcesso.Principal) && meus)
                return Forbid();

            if (dados.UltimaMensagemPublicaId < 0
                || dados.UltimaNotaInternaId < 0)
            {
                return BadRequest("Os identificadores não podem ser negativos.");
            }

            var administrador = EhAdministrador();

            if (!administrador && dados.UltimaNotaInternaId > 0)
                return Forbid();

            var todos = administrador && !meus;

            var chamadoVisivel = await _context.Chamados.AnyAsync(
                chamado => chamado.Id == id
                && (todos || chamado.SolicitanteId == usuarioId));

            if (!chamadoVisivel)
                return NotFound();

            if (dados.UltimaMensagemPublicaId > 0)
            {
                var mensagemValida = await _context.MensagensChamados
                    .AnyAsync(mensagem =>
                        mensagem.ChamadoId == id
                        && mensagem.Id == dados.UltimaMensagemPublicaId
                        && !mensagem.NotaInterna);

                if (!mensagemValida)
                    return BadRequest("A mensagem pública informada é inválida.");
            }

            if (dados.UltimaNotaInternaId > 0)
            {
                var notaValida = await _context.MensagensChamados
                    .AnyAsync(mensagem =>
                        mensagem.ChamadoId == id
                        && mensagem.Id == dados.UltimaNotaInternaId
                        && mensagem.NotaInterna);

                if (!notaValida)
                    return BadRequest("A nota interna informada é inválida.");
            }

            if (dados.UltimaMensagemPublicaId == 0
                && dados.UltimaNotaInternaId == 0)
            {
                return NoContent();
            }

            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT registrar_leitura_chamado({id}, {usuarioId}, {dados.UltimaMensagemPublicaId}, {dados.UltimaNotaInternaId});");

            return NoContent();
        }

        [HttpGet]
        public async Task<IActionResult> Listar(
            int id,
            [FromQuery] bool meus = false,
            [FromQuery] long? antesDe = null)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId)) return Unauthorized();
            if (meus && User.IsInRole(PerfisAcesso.Principal)) return Forbid();

            if (antesDe.HasValue && antesDe.Value <= 0)
            {
                return BadRequest(new
                {
                    mensagem = "o cursor informado é inválido."
                });
            }

            var todos = EhAdministrador() && !meus;

            var chamado = await _context.Chamados.AsNoTracking()
                .Where(item => item.Id == id
                    && (todos || item.SolicitanteId == usuarioId))
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (chamado is null) return NotFound();

            var consulta = _context.MensagensChamados.AsNoTracking()
                 .Where(mensagem => mensagem.ChamadoId == id);

            if (!EhAdministrador())
            {
                consulta = consulta.Where(mensagem => !mensagem.NotaInterna);
            }

            if (antesDe.HasValue)
            {
                consulta = consulta.Where(
                    mensagem => mensagem.Id < antesDe.Value);
            }

            var mensagens = await consulta
                .OrderByDescending(mensagem => mensagem.Id)
                .Take(51)
                .Select(mensagem => new
                {
                    mensagem.Id,
                    mensagem.AutorNome,
                    mensagem.Conteudo,
                    mensagem.DataEnvio,
                    mensagem.NotaInterna,
                    MinhaMensagem = mensagem.AutorId == usuarioId,
                    Anexos = mensagem.Anexos
                    .OrderBy(anexo => anexo.Ordem)
                    .Select(anexo => new
                    {
                        anexo.Id,
                        anexo.NomeOriginal,
                        anexo.TipoConteudo,
                        anexo.TamanhoBytes
                    }).ToArray()
                })
                .ToListAsync(HttpContext.RequestAborted);

            var temAnteriores = mensagens.Count > 50;

            if (temAnteriores) mensagens.RemoveAt(50);

            mensagens.Reverse();

            return Ok(new
            {
                mensagens = mensagens,
                temAnteriores = temAnteriores,
                ProximoAntesDe = temAnteriores
                    ? (long?)mensagens[0].Id
                    : null,
                PodeEnviar = PodeEnviar(chamado, usuarioId),
                PodeVerNotasInternas = EhAdministrador(),
                PodeEnviarNotaInterna = PodeEnviarNotaInterna(chamado, usuarioId),
                chamado.Situacao
            });
        }

        [HttpGet("anexos/{anexoId:guid}")]
        public async Task<IActionResult> BaixarAnexo(
            int id,
            Guid anexoId,
            [FromQuery] bool meus = false )
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId)) return Unauthorized();
            if (meus && User.IsInRole(PerfisAcesso.Principal)) return Forbid();

            var administrador = EhAdministrador();
            var todos = administrador && !meus;

            var anexo = await _context.AnexosMensagens.AsNoTracking()
                .Where(item => item.Id == anexoId
                    && item.Mensagem.ChamadoId == id
                    && (todos || item.Mensagem.Chamado.SolicitanteId == usuarioId)
                    && (administrador || !item.Mensagem.NotaInterna))
                .Select(item => new
                {
                    item.Id,
                    item.NomeOriginal,
                    item.TipoConteudo
                })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (anexo is null) return NotFound();

            var arquivo = _armazenamentoAnexos.AbrirLeitura(anexo.Id);

            if (arquivo is null) return NotFound();

            Response.Headers.CacheControl = "private, no-store";
            Response.Headers["X-Content-Type-Options"] = "nosniff";

            return File(
                arquivo,
                anexo.TipoConteudo,
                anexo.NomeOriginal,
                enableRangeProcessing: false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Enviar(
    int id,
    [FromBody] EnviarMensagemChamadoRequest dados,
    [FromQuery] bool meus = false)
        {
            return GravarMensagemAsync(
                id, dados, meus, Array.Empty<AnexoPreparado>());
        }

        [HttpPost("com-anexos")]
        [Consumes("multipart/form-data")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(33 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 33 * 1024 * 1024)]
        public async Task<IActionResult> EnviarComAnexos(
            int id,
            [FromForm] EnviarMensagemComAnexosRequest dados,
            [FromQuery] bool meus = false)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId)) return Unauthorized();
            if (meus && User.IsInRole(PerfisAcesso.Principal)) return Forbid();
            if (dados.NotaInterna && !EhAdministrador()) return Forbid();

            if (dados.IdEnvio == Guid.Empty)
                return BadRequest(new
                {
                    mensagem = "O identificador do envio é obrigatório."
                });

            var todos = EhAdministrador() && !meus;

            var visivel = await _context.Chamados.AsNoTracking()
                .AnyAsync(chamado => chamado.Id == id
                    && (todos || chamado.SolicitanteId == usuarioId),
                    HttpContext.RequestAborted);

            if (!visivel) return NotFound();

            var administrador = EhAdministrador();

            var envioAnterior = await _context.MensagensChamados.AsNoTracking()
                .AnyAsync(item => item.ChamadoId == id
                    && item.AutorId == usuarioId
                    && item.IdEnvio == dados.IdEnvio
                    && (administrador || !item.NotaInterna),
                    HttpContext.RequestAborted);

            List<AnexoPreparado> anexos;

            try
            {
                anexos = await ValidadorAnexos.PrepararAsync(
                    dados.Arquivos,
                    HttpContext.RequestAborted,
                    permitirMp3Anterior: envioAnterior);
            }
            catch (InvalidDataException falha)
            {
                return BadRequest(new { mensagem = falha.Message });
            }

            var mensagem = new EnviarMensagemChamadoRequest
            {
                Conteudo = dados.Conteudo ?? string.Empty,
                IdEnvio = dados.IdEnvio,
                NotaInterna = dados.NotaInterna
            };

            return await GravarMensagemAsync(id, mensagem, meus, anexos);
        }

        private static bool AnexosConferem(
            MensagemChamado mensagem,
            IReadOnlyList<AnexoPreparado> recebidos)
        {
            var gravados = mensagem.Anexos
                .OrderBy(anexo => anexo.Ordem)
                .ToList();

            if (gravados.Count != recebidos.Count) return false;

            for (var i = 0; i < gravados.Count; i++)
            {
                if (gravados[i].NomeOriginal != recebidos[i].NomeOriginal
                    || gravados[i].TipoConteudo != recebidos[i].TipoConteudo
                    || gravados[i].TamanhoBytes != recebidos[i].Conteudo.LongLength
                    || gravados[i].Sha256 != recebidos[i].Sha256)
                    return false;
            }

            return true;
        }

        private async Task<IActionResult> GravarMensagemAsync(
            int id,
            EnviarMensagemChamadoRequest dados,
            bool meus,
            IReadOnlyList<AnexoPreparado> anexos)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId)) return Unauthorized();
            if (meus && User.IsInRole(PerfisAcesso.Principal)) return Forbid();

            var conteudo = dados.Conteudo?.Trim() ?? string.Empty;

            if ((conteudo.Length == 0 && anexos.Count == 0) ||
                conteudo.Length > 4000)
            {
                return BadRequest(new
                {
                    mensagem = "Escreva uma mensagem de até 4000 caracteres ou envie um anexo."
                });
            }

            if (dados.IdEnvio == Guid.Empty)
                return BadRequest(new
                {
                    mensagem = "O identificador do envio é obrigatório."
                });

            if (dados.NotaInterna && !EhAdministrador()) return Forbid();

            await using var transacao = await _context.Database
                .BeginTransactionAsync(HttpContext.RequestAborted);

            var todos = EhAdministrador() && !meus;

            var chamado = await _context.Chamados
                .FromSqlInterpolated($"""
            SELECT * FROM "Chamados"
            WHERE "Id" = {id}
              AND ({todos} OR "SolicitanteId" = {usuarioId})
            FOR UPDATE
            """)
                .AsNoTracking()
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (chamado is null) return NotFound();

            var existente = await _context.MensagensChamados.AsNoTracking()
                .Include(mensagem => mensagem.Anexos)
                .SingleOrDefaultAsync(mensagem =>
                    mensagem.ChamadoId == id
                    && mensagem.AutorId == usuarioId
                    && mensagem.IdEnvio == dados.IdEnvio,
                    HttpContext.RequestAborted);

            if (existente is not null)
            {
                if (existente.NotaInterna && !EhAdministrador()) return Forbid();

                if (existente.Conteudo != conteudo
                    || existente.NotaInterna != dados.NotaInterna
                    || !AnexosConferem(existente, anexos))
                {
                    return Conflict(new
                    {
                        mensagem = "Este identificador já foi usado em outra mensagem ou com outros anexos."
                    });
                }

                await AvisarConversaAsync(existente, chamado.SolicitanteId);
                return Ok(ExibirMensagem(existente, usuarioId));
            }

            if (chamado.Situacao == SituacaoChamado.Fechado)
                return Conflict(new
                {
                    mensagem = "O chamado está fechado e não aceita novas mensagens."
                });

            var autorizado = dados.NotaInterna
                ? PodeEnviarNotaInterna(chamado, usuarioId)
                : PodeEnviar(chamado, usuarioId);

            if (!autorizado)
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    mensagem = dados.NotaInterna
                        ? "Somente o responsável pode registrar notas internas."
                        : "Somente o solicitante e o responsável podem enviar mensagens."
                });

            var autor = await _context.Users.AsNoTracking()
                .Where(usuario => usuario.Id == usuarioId)
                .Select(usuario => new { usuario.NomeCompleto })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (autor is null) return Unauthorized();

            var nova = new MensagemChamado
            {
                ChamadoId = id,
                AutorId = usuarioId,
                AutorNome = string.IsNullOrWhiteSpace(autor.NomeCompleto)
                    ? "Usuário"
                    : autor.NomeCompleto.Trim(),
                Conteudo = conteudo,
                NotaInterna = dados.NotaInterna,
                DataEnvio = DateTimeOffset.UtcNow,
                IdEnvio = dados.IdEnvio
            };

            var salvos = new List<Guid>();
            var tentouConfirmar = false;

            try
            {
                var ordem = 0;

                foreach (var arquivo in anexos)
                {
                    var anexo = new AnexoMensagem
                    {
                        NomeOriginal = arquivo.NomeOriginal,
                        TipoConteudo = arquivo.TipoConteudo,
                        TamanhoBytes = arquivo.Conteudo.LongLength,
                        Sha256 = arquivo.Sha256,
                        Ordem = ordem++
                    };

                    await _armazenamentoAnexos.SalvarAsync(
                        anexo.Id, arquivo.Conteudo, HttpContext.RequestAborted);

                    salvos.Add(anexo.Id);
                    nova.Anexos.Add(anexo);
                }

                _context.MensagensChamados.Add(nova);

                await _context.SaveChangesAsync(HttpContext.RequestAborted);
                tentouConfirmar = true;
                await transacao.CommitAsync(HttpContext.RequestAborted);
            }
            catch (Exception falha)
            {
                if (!tentouConfirmar)
                {
                    try
                    {
                        await transacao.RollbackAsync(CancellationToken.None);
                    }
                    catch (Exception falhaRollback)
                    {
                        _logger.LogError(
                            falhaRollback,
                            "Falha ao desfazer o envio do chamado {ChamadoId}.",
                            id);
                    }

                    foreach (var anexoId in salvos)
                    {
                        try
                        {
                            _armazenamentoAnexos.Excluir(anexoId);
                        }
                        catch (Exception falhaLimpeza)
                        {
                            _logger.LogError(
                                falhaLimpeza,
                                "Falha ao remover o anexo não confirmado {AnexoId}.",
                                anexoId);
                        }
                    }
                }
                else
                {
                    _logger.LogError(
                        falha,
                        "Resultado incerto ao confirmar o envio {IdEnvio} do chamado {ChamadoId}. Os arquivos foram preservados para conferência.",
                        dados.IdEnvio,
                        id);
                }

                throw;
            }

            await AvisarConversaAsync(nova, chamado.SolicitanteId);

            return StatusCode(
                StatusCodes.Status201Created,
                ExibirMensagem(nova, usuarioId));
        }
    }
}

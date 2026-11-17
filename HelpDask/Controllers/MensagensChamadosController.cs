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

        public MensagensChamadosController(
            HelpDaskContext context,
            IHubContext<ConversasHub> conversas,
            ILogger<MensagensChamadosController> logger)
        {
            _context = context;
            _conversas = conversas;
            _logger = logger;
        }

        private async Task AvisarConversaAsync(MensagemChamado mensagem)
        {
            try
            {
                var grupo = mensagem.NotaInterna
                    ? ConversasHub.GrupoInterno(mensagem.ChamadoId)
                    : ConversasHub.GrupoPublico(mensagem.ChamadoId);

            await _conversas.Clients.Group(grupo).SendAsync(
                "ConversaAtualizada",
                mensagem.ChamadoId);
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
                MinhaMensagem = mensagem.AutorId == usuarioId
            };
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
                    MinhaMensagem = mensagem.AutorId == usuarioId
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enviar(
            int id,
            [FromBody] EnviarMensagemChamadoRequest dados,
            [FromQuery] bool meus = false)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId)) return Unauthorized();
            if (meus && User.IsInRole(PerfisAcesso.Principal)) return Forbid();

            var conteudo = dados.Conteudo?.Trim() ?? string.Empty;

            if (conteudo.Length == 0 || conteudo.Length > 4000)
            {
                return BadRequest(new
                {
                    mensagem = "Escreva uma mensagem até 4000 caracteres."
                });
            }

            if (dados.IdEnvio == Guid.Empty)
            {
                return BadRequest(new
                {
                    mensagem = "O indentificador do envio é obrigatório."
                });
            }

            if (dados.NotaInterna && !EhAdministrador())
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    mensagem = "sua conta não tem acesso às notas internas."
                });
            }

            await using var transacao = await _context.Database
                .BeginTransactionAsync(HttpContext.RequestAborted);

            var todos = EhAdministrador() && !meus;

            // Mantém o chamado bloqueado durante o envio para impedir
            // que uma mensagem seja gravada após o fechamento.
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
                .SingleOrDefaultAsync(mensagem =>
                mensagem.ChamadoId == id
                && mensagem.AutorId == usuarioId
                && mensagem.IdEnvio == dados.IdEnvio,
                HttpContext.RequestAborted);

            if (existente is not null)
            {
                if (existente.NotaInterna && !EhAdministrador())
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        mensagem = "Sua conta não tem acesso às notas internas."
                    });
                }

                if (existente.Conteudo != conteudo
                    || existente.NotaInterna != dados.NotaInterna)
                {
                    return Conflict(new
                    {
                        mensagem = "Este identificador já foi usando em outra mensagem."
                    });
                }

                await AvisarConversaAsync(existente);
                return Ok(ExibirMensagem(existente, usuarioId));
            }

            if(chamado.Situacao == SituacaoChamado.Fechado)
            {
                return Conflict(new
                {
                    mensagem = "o chamado está fechado e não aceita novas mensagens."
                });
            }

            var autorizado = dados.NotaInterna
                ? PodeEnviarNotaInterna (chamado, usuarioId)
                : PodeEnviar(chamado, usuarioId);

            if (!autorizado)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    mensagem = dados.NotaInterna
                        ? "Somente o responsável pode registrar notas internas."
                        : "Somente o solicitante e o responável podem enviar mensagens."
                });
            }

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

            _context.MensagensChamados.Add(nova);

            await _context.SaveChangesAsync(HttpContext.RequestAborted);
            await transacao.CommitAsync(HttpContext.RequestAborted);

            await AvisarConversaAsync(nova);

            return StatusCode(
                StatusCodes.Status201Created,
                ExibirMensagem(nova, usuarioId));
        }
    }
}

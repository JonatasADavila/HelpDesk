using System.Security.Claims;
using HelpDask.Contracts;
using HelpDask.Data;
using HelpDask.Migrations;
using HelpDask.Models;
using HelpDask.Security;
using HelpDask.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/chamados")]
    [Authorize(Roles =
        PerfisAcesso.Principal + "," +
        PerfisAcesso.Administrador + "," +
        PerfisAcesso.Funcionario)]
    public class ChamadosController : ControllerBase
    {
        private readonly HelpDaskContext _context;
        private readonly CriacaoChamadoService _criacao;

        public ChamadosController(
            HelpDaskContext context,
            CriacaoChamadoService criacao)
        {
            _context = context;
            _criacao = criacao;
        }

        private bool ExibirProtocoloGeral()
        {
            return User.IsInRole(PerfisAcesso.Principal)
                || User.IsInRole(PerfisAcesso.Administrador);
        }

        private IQueryable<Chamado> ChamadosVisiveis(
            bool somenteMeus = false)
        {
            var consulta = _context.Chamados.AsNoTracking();

            if (!somenteMeus && ExibirProtocoloGeral())
            {
                return consulta;
            }

            var solicitanteId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(solicitanteId))
            {
                return consulta.Where(chamado => false);
            }

            return consulta.Where(chamado =>
                chamado.SolicitanteId == solicitanteId);
        }

        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] bool meus = false)
        {
            if (meus && User.IsInRole(PerfisAcesso.Principal))
            {
                return Forbid();
            }

            var exibirProtocoloGeral =
                !meus && ExibirProtocoloGeral();

            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var chamados = await ChamadosVisiveis(meus)
                .OrderByDescending(chamado => chamado.Id)
                .Take(50)
                .Select(chamado => new
                {
                    chamado.Id,
                    chamado.NumeroPessoal,

                    SolicitanteNome = chamado.Solicitante != null
                        ? chamado.Solicitante.NomeCompleto
                        : null,

                    SetorNome = chamado.Setor != null
                        ? chamado.Setor.Nome
                        : null,

                    chamado.Prioridade,

                    ResponsavelNome = chamado.Responsavel != null
                        ? chamado.Responsavel.NomeCompleto
                        : null,

                    PossuiResponsavel = chamado.ResponsavelId != null,

                    SouResponsavel = chamado.ResponsavelId != null
                        && chamado.ResponsavelId == usuarioId,

                    chamado.DataResolucao,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,
                    chamado.Situacao,
                    chamado.DataAbertura
                })
                .ToListAsync(HttpContext.RequestAborted);

            return Ok(chamados);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObterPorId(
            int id,
            [FromQuery] bool meus = false)
        {
            if (meus && User.IsInRole(PerfisAcesso.Principal))
            {
                return Forbid();
            }

            var exibirProtocoloGeral =
                !meus && ExibirProtocoloGeral();

            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var chamado = await ChamadosVisiveis(meus)
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.Id,
                    chamado.NumeroPessoal,

                    SolicitanteNome = chamado.Solicitante != null
                        ? chamado.Solicitante.NomeCompleto
                        : null,

                    SetorNome = chamado.Setor != null
                        ? chamado.Setor.Nome
                        : null,

                    chamado.Prioridade,

                    ResponsavelNome = chamado.Responsavel != null
                        ? chamado.Responsavel.NomeCompleto
                        : null,

                    PossuiResponsavel = chamado.ResponsavelId != null,

                    SouResponsavel = chamado.ResponsavelId != null
                        && chamado.ResponsavelId == usuarioId,

                    chamado.DataResolucao,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,
                    chamado.Situacao,
                    chamado.DataAbertura
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (chamado is null)
            {
                return NotFound();
            }

            return Ok(chamado);
        }

        [HttpPatch("{id:int}/responsavel")]
        [Authorize(Roles =
            PerfisAcesso.Principal + "," +
            PerfisAcesso.Administrador)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AtribuirAMim(int id)
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var quantidade = await ChamadosVisiveis()
                .Where(chamado =>
                    chamado.Id == id
                    && chamado.ResponsavelId == null
                    && chamado.Situacao != SituacaoChamado.Fechado)
                .ExecuteUpdateAsync(
                    atualizacoes => atualizacoes.SetProperty(
                        chamado => chamado.ResponsavelId,
                        usuarioId),
                    HttpContext.RequestAborted);

            if (quantidade > 0)
            {
                return NoContent();
            }

            var atual = await ChamadosVisiveis()
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.ResponsavelId,
                    chamado.Situacao
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (atual is null)
            {
                return NotFound();
            }

            if (atual.Situacao == SituacaoChamado.Fechado)
            {
                return Conflict(new
                {
                    mensagem = "Chamados fechados não podem ser assumidos."
                });
            }

            if (atual.ResponsavelId == usuarioId)
            {
                return NoContent();
            }

            return Conflict(new
            {
                mensagem =
                    "Este chamado já foi assumido por outra pessoa. As informações serão atualizadas."
            });
        }

        [HttpPatch("{id:int}/situacao")]
        [Authorize(Roles =
            PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlterarSituacao(
            int id,
            [FromBody] AlterarSituacaoChamadoRequest dados)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var atual = await ChamadosVisiveis()
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.ResponsavelId,
                    chamado.Situacao,
                    chamado.DataResolucao
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (atual is null)
            {
                return NotFound();
            }

            if (atual.ResponsavelId != usuarioId)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    mensagem =
                        "Somente o responsável pode alterar a situação deste chamado."
                });
            }

            if (atual.Situacao != dados.SituacaoAtual)
            {
                return Conflict(new
                {
                    mensagem =
                        "A situação mudou desde a consulta. As informações serão atualizadas."
                });
            }

            if (atual.Situacao == dados.NovaSituacao)
            {
                return NoContent();
            }

            if (atual.Situacao == SituacaoChamado.Fechado)
            {
                return Conflict(new
                {
                    mensagem =
                        "O chamado está fechado e não pode ser reaberto."
                });
            }

            if (dados.NovaSituacao == SituacaoChamado.Fechado
                && atual.Situacao != SituacaoChamado.Resolvido)
            {
                return Conflict(new
                {
                    mensagem = "Resolva o chamado antes de fechá-lo."
                });
            }

            DateTimeOffset? dataResolucao = null;

            if (dados.NovaSituacao == SituacaoChamado.Resolvido)
            {
                dataResolucao = DateTimeOffset.UtcNow;
            }
            else if (dados.NovaSituacao == SituacaoChamado.Fechado)
            {
                dataResolucao = atual.DataResolucao;
            }

            var quantidade = await ChamadosVisiveis()
                .Where(chamado =>
                    chamado.Id == id
                    && chamado.ResponsavelId == usuarioId
                    && chamado.Situacao == dados.SituacaoAtual
                    && chamado.Situacao != SituacaoChamado.Fechado)
                .ExecuteUpdateAsync(
                    atualizacoes => atualizacoes
                        .SetProperty(
                            chamado => chamado.Situacao,
                            dados.NovaSituacao)
                        .SetProperty(
                            chamado => chamado.DataResolucao,
                            dataResolucao),
                    HttpContext.RequestAborted);

            if (quantidade == 0)
            {
                return Conflict(new
                {
                    mensagem =
                        "O chamado mudou durante a alteração. As informações serão atualizadas."
                });
            }

            return NoContent();
        }

        [HttpPost]
        [Authorize(Policy = PoliticasAcesso.CriarChamados)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Criar(
            [FromBody] CriarChamadoRequest dados)
        {
            var solicitanteId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(solicitanteId))
            {
                return Unauthorized();
            }

            try
            {
                var chamado = await _criacao.CriarAsync(
                    solicitanteId,
                    dados.Titulo,
                    dados.Descricao,
                    HttpContext.RequestAborted);

                var exibirProtocoloGeral = ExibirProtocoloGeral();

                return StatusCode(StatusCodes.Status201Created, new
                {
                    chamado.Id,
                    chamado.NumeroPessoal,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,
                    chamado.Situacao,
                    chamado.DataAbertura
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    mensagem =
                        "Não foi possível concluir a numeração devido a acessos simultâneos. Tente novamente."
                });
            }
        }
    }
}
using HelpDask.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HelpDask.Contracts;
using HelpDask.Models;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using HelpDask.Services;
using Microsoft.IdentityModel.Tokens;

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
                ! meus && ExibirProtocoloGeral();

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
                        :null,
                    chamado.Prioridade,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,
                    chamado.Situacao,
                    chamado.DataAbertura
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if(chamado is null)
            {
                return NotFound();
            }

            return Ok(chamado);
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
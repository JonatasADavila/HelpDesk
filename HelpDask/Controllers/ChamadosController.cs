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

        private IQueryable<Chamado> ChamadosVisiveis()
        {

            var consulta = _context.Chamados.AsNoTracking();

            var podemosVerTodos = 
                User.IsInRole(PerfisAcesso.Principal) ||
                User.IsInRole(PerfisAcesso.Administrador);

            if (podemosVerTodos)
            {
                return consulta;
            }

            var solicitanteId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return consulta.Where(chamado =>
            solicitanteId != null 
            && chamado.SolicitanteId == solicitanteId);
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var exibirProtocoloGeral = ExibirProtocoloGeral();
            var chamados = await ChamadosVisiveis()
                .OrderByDescending(chamado => chamado.Id)
                .Take(50)
                .Select(chamado => new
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
                })
                .ToListAsync();

            return Ok(chamados);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObterPorId(int id)
        {
            var exibirProtocoloGeral = ExibirProtocoloGeral();

            var chamado = await ChamadosVisiveis()
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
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
                })
                .FirstOrDefaultAsync();
            
            if(chamado is null)
            {
                return NotFound();
            }

            return Ok(chamado);
        }

        [HttpPost]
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
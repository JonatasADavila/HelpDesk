using HelpDask.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HelpDask.Contracts;
using HelpDask.Models;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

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

        public ChamadosController(HelpDaskContext context)
        {
            _context = context;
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
            var chamados = await ChamadosVisiveis()
                .OrderByDescending(chamado => chamado.Id)
                .Take(50)
                .Select(chamado => new
                {
                    chamado.Id,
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
           var chamado = await ChamadosVisiveis()
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.Id,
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

            var chamado = new Chamado
            {
                Titulo = dados.Titulo.Trim(),
                Descricao = dados.Descricao.Trim(),
                DataAbertura = DateTimeOffset.UtcNow,
                SolicitanteId = solicitanteId
            };

            _context.Chamados.Add(chamado);
            await _context.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new
            {
                chamado.Id,
                chamado.Titulo,
                chamado.Descricao,
                chamado.Situacao,
                chamado.DataAbertura
            });
        }
    } 
}
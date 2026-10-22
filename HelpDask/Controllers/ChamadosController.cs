using HelpDask.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HelpDask.Contracts;
using HelpDask.Models;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/chamados")]
    public class ChamadosController : ControllerBase
    {
        private readonly HelpDaskContext _context;

        public ChamadosController(HelpDaskContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var chamados = await _context.Chamados
                .AsNoTracking()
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
            var chamado = await _context.Chamados
                .AsNoTracking()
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
        public async Task<IActionResult> Criar(
            [FromBody] CriarChamadoRequest dados)
        {
            var chamado = new Chamado
            {
                Titulo = dados.Titulo.Trim(),
                Descricao = dados.Descricao.Trim(),
                DataAbertura = DateTimeOffset.UtcNow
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
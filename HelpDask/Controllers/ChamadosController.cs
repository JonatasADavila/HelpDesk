using HelpDask.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
                    chamado.Descricao
                })
                .ToListAsync();

            return Ok(chamados);
        }
    }
}
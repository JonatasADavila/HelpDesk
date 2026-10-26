using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using HelpDask.Models;
using HelpDask.Data;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace HelpDask.Pages
{
    [Authorize(Roles =
        PerfisAcesso.Principal + "," +
        PerfisAcesso.Administrador + "," +
        PerfisAcesso.Funcionario)]
    public class AbrirChamadoModel : PageModel
    {
        private readonly HelpDaskContext _context;

        public AbrirChamadoModel(HelpDaskContext context)
        {
            _context = context;
        }

        [BindProperty]
        [Required(ErrorMessage = "Informe o título do problema.")]
        [StringLength(100, ErrorMessage = "O título deve ter até 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Descreva o problema.")]
        [StringLength(2000, ErrorMessage = "A descrição deve ter até 2000 caracteres.")]


        public string Descricao { get; set; } = string.Empty;

        [TempData]
        public string? MensagemSucesso { get; set; }
        public void OnGet()
        {

        }
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var solicitanteId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if(string.IsNullOrEmpty(solicitanteId))
            {
                return Unauthorized();
            }

            var chamado = new Chamado
            {
                Titulo = this.Titulo,
                Descricao = this.Descricao,
                DataAbertura = DateTimeOffset.UtcNow,
                SolicitanteId = solicitanteId,
            };

            _context.Chamados.Add(chamado);
            await _context.SaveChangesAsync();

            MensagemSucesso = $"Chamado nº {chamado.Id} aberto com sucesso.";

            return RedirectToPage();
        }
    }
}

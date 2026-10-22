using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using HelpDask.Models;
using HelpDask.Data;

namespace HelpDask.Pages
{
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

            var chamado = new Chamado
            {
                Titulo = this.Titulo,
                Descricao = this.Descricao,
                DataAbertura = DateTimeOffset.UtcNow
            };

            _context.Chamados.Add(chamado);
            await _context.SaveChangesAsync();

            MensagemSucesso = $"Chamado nº {chamado.Id} aberto com sucesso.";

            return RedirectToPage();
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace HelpDask.Pages
{
    public class AbrirChamadoModel : PageModel
    {
        [BindProperty]
        [Required(ErrorMessage = "Informe o título do problema.")]
        [StringLength(100, ErrorMessage = "O título deve ter até 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Descreva o problema.")]
        [StringLength(2000, ErrorMessage = "A descrição deve ter até 2000 caracteres.")]
        public string Descricao { get; set; } = string.Empty;

        public bool Enviado { get; set; }
        public void OnGet()
        {

        }
        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            Enviado = true;
            return Page();
        
      }
    }
}

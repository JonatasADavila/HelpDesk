using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using HelpDask.Services;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Pages
{
    [Authorize(Roles =
        PerfisAcesso.Principal + "," +
        PerfisAcesso.Administrador + "," +
        PerfisAcesso.Funcionario)]
    public class AbrirChamadoModel : PageModel
    {
        private readonly CriacaoChamadoService _criacao;

        public AbrirChamadoModel(CriacaoChamadoService criacao)
        {
            _criacao = criacao;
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

            if (string.IsNullOrEmpty(solicitanteId))
            {
                return Unauthorized();
            }

            try
            {
                var chamado = await _criacao.CriarAsync(
                    solicitanteId,
                    Titulo,
                    Descricao,
                     HttpContext.RequestAborted);

                MensagemSucesso =
                    $"Seu chamado nº {chamado.NumeroPessoal} foi aberto. "
                    + $"Protocolo geral: #{chamado.Id}.";

                return RedirectToPage();
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(
                    String.Empty,
                    "Não foi possível concluir a numeração devido a acessos simultâneos. tente novamente.");

                return Page();
            }
        }
    }
}

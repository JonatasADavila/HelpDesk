using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using HelpDask.Services;
using Microsoft.EntityFrameworkCore;
using HelpDask.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDask.Pages
{
    [Authorize(Policy = PoliticasAcesso.CriarChamados)]
    public class AbrirChamadoModel(CriacaoChamadoService criacao, HelpDaskContext contexto) : PageModel
    {

        [BindProperty]
        [Required(ErrorMessage = "Informe o título do problema.")]
        [StringLength(100, ErrorMessage = "O título deve ter até 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Descreva o problema.")]
        [StringLength(2000, ErrorMessage = "A descrição deve ter até 2000 caracteres.")]


        public string Descricao { get; set; } = string.Empty;

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "Selecione uma categoria.")]
        public int CategoriaId { get; set; }

        public IEnumerable<SelectListItem> Categorias { get; private set; } = [];

        [TempData]
        public string? MensagemSucesso { get; set; }
        public async Task OnGetAsync()
        {
            var categorias = await contexto.CategoriasChamados.AsNoTracking()
                .OrderBy(categoria => categoria.Nome == "Outros")
                .ThenBy(categoria => categoria.Nome)
                .ThenBy(categoria => categoria.Id)
                .ToListAsync(HttpContext.RequestAborted);

            Categorias = new SelectList(categorias, "Id", "Nome", CategoriaId);
        }
        public async Task<IActionResult> OnPostAsync()
        {
            await OnGetAsync();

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
                var chamado = await criacao.CriarAsync(
                     solicitanteId,
                     Titulo,
                     Descricao,
                     CategoriaId,
                     HttpContext.RequestAborted);

                if (chamado is null)
                {
                    ModelState.AddModelError(nameof(CategoriaId), "A categoria selecionada não existe.");
                    return Page();
                }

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

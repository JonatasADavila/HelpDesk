using System.ComponentModel.DataAnnotations;

namespace HelpDask.Contracts
{
    public class CriarChamadoRequest
    {
        [Required(ErrorMessage = "Informe o título do problema.")]
        [StringLength(100, ErrorMessage = "O título do problema deve ter até 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descreva o problema.")]
        [StringLength(500, ErrorMessage = "A descrição deve ter até 2000 caracteres.")]
        public string Descricao { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecione uma categoria.")]
        public int CategoriaId { get; set; }
    }
}

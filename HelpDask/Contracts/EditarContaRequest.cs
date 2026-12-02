using System.ComponentModel.DataAnnotations;

namespace HelpDask.Contracts
{
    public class EditarContaRequest
    {
        [Required(ErrorMessage = "Informe o nome completo.")]
        [StringLength(120, ErrorMessage = "O nome deve ter até 120 caracteres.")]
        public string NomeCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o e-mail.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [StringLength(256, ErrorMessage = "O e-mail deve ter até 256 caracteres.")]
        public string Email { get; set; } = string.Empty;

        public int? SetorId { get; set; }
        public bool? Ativa { get; set; }
    }
}

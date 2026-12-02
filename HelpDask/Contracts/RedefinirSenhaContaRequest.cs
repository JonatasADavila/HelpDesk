using System.ComponentModel.DataAnnotations;

namespace HelpDask.Contracts
{
    public class RedefinirSenhaContaRequest
    {
        [Required(ErrorMessage = "Informe a nova senha.")]
        [StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")]
        public string NovaSenha { get; set; } = string.Empty;
    }
}
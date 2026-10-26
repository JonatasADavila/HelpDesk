using System.ComponentModel.DataAnnotations;

namespace HelpDask.Contracts
{
    public class LoginRequest
    {
        [Required(ErrorMessage = "Informe seu email")]
        [EmailAddress(ErrorMessage = "Informe um email válido")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe sua senha")]
        public string Senha { get; set; } = string.Empty;
    }
}

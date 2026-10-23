using Microsoft.AspNetCore.Identity;

namespace HelpDask.Models
{
    public class Usuario : IdentityUser
    {
        public string NomeCompleto { get; set; } = string.Empty;
    }
}

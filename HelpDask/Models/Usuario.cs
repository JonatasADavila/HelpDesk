using Microsoft.AspNetCore.Identity;

namespace HelpDask.Models
{
    public class Usuario : IdentityUser
    {
        public string NomeCompleto { get; set; } = string.Empty;
        public int?  SetorId { get; set; }
        public Setor? Setor { get; set; }
        public bool Ativa { get; set; } = true;
    }
}

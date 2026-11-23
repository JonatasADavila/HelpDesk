using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace HelpDask.Contracts
{
    public class EnviarMensagemComAnexosRequest
    {
        [StringLength(4000,
            ErrorMessage = "A mensagem deve ter até 4000 caracteres.")]
        public string? Conteudo { get; set; } = string.Empty;

        public Guid IdEnvio { get; set; }

        public bool NotaInterna { get; set; }

        [MaxLength(3,
            ErrorMessage = "Envie ao máximo 3 arquivo por mensagem.")]
        public List<IFormFile> Arquivos { get; set; } = new List<IFormFile>();
    }
}

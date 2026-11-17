using System.ComponentModel.DataAnnotations;

namespace HelpDask.Contracts
{
    public class EnviarMensagemChamadoRequest
    {
        [Required(ErrorMessage = "Escrever uma mensagem.")]
        [StringLength(4000, ErrorMessage = "A menssagem deve ter até 4000 caracteres.")]
        public string Conteudo { get; set; } = string.Empty;

        public Guid IdEnvio { get; set; }
        public bool NotaInterna { get; set; }
    }
}

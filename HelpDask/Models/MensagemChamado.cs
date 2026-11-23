namespace HelpDask.Models
{
    public class MensagemChamado
    {
        public long Id { get; set; }
        public int ChamadoId { get; set; }
        public Chamado Chamado { get; set; } = null!;
        public string AutorId { get; set; } = string.Empty;
        public Usuario Autor { get; set; } = null!;
        public string AutorNome { get; set; } = string.Empty;
        public string Conteudo { get; set; } = string.Empty;
        public bool NotaInterna { get; set; }
        public DateTimeOffset DataEnvio { get; set; }
        public Guid IdEnvio { get; set; }
        public ICollection<AnexoMensagem> Anexos { get; set; } = new List<AnexoMensagem>();
    }
}

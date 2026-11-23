namespace HelpDask.Models
{
    public class AnexoMensagem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public long MensagemId { get; set; }
        public MensagemChamado Mensagem { get; set; } = null!;
        public string NomeOriginal { get; set; } = string.Empty;
        public string TipoConteudo { get; set; } = string.Empty;
        public long TamanhoBytes { get; set; }
        public string Sha256 { get; set; } = string.Empty;
        public int Ordem { get; set; }
    }
}

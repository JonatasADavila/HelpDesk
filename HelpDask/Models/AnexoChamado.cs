namespace HelpDask.Models
{
    public class AnexoChamado
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public int ChamadoId { get; set; }
        public Chamado Chamado { get; set; } = null!;
        public string NomeOriginal { get; set; } = string.Empty;
        public string TipoConteudo { get; set; } = string.Empty;
        public long TamanhoBytes { get; set; }
        public string Sha256 { get; set; } = string.Empty;
        public int Ordem { get; set; }
    }
}

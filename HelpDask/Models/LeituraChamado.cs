namespace HelpDask.Models
{
    public class LeituraChamado
    {
        public int ChamadoId { get; set; }
        public Chamado Chamado { get; set; } = null!;

        public string UsuarioId { get; set; } = string.Empty;
        public Usuario Usuario { get; set; } = null!;

        public long UltimaMensagemPublicaId { get; set; }
        public long UltimaNotaInternaId { get; set; }

        public DateTimeOffset DataLeitura { get; set; }
    }
}
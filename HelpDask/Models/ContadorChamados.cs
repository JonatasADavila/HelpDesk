namespace HelpDask.Models
{
    public class ContadorChamados
    {
        public string SolicitanteId { get; set; } = string.Empty;

        public int UltimoNumero { get; set; }

        public Guid Versao { get; set; } = Guid.NewGuid();
    }
}

namespace HelpDask.Models
{
    public class Chamado
    {
        public int Id { get; set; }

        public int? NumeroPessoal { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Descricao { get; set; } = string.Empty;

        public SituacaoChamado Situacao { get; set; } = SituacaoChamado.Aberto;

        public DateTimeOffset? DataAbertura { get; set; }

        public String? SolicitanteId { get; set; }
        public Usuario? Solicitante { get; set; }
    }
}

namespace HelpDask.Models
{
    public class Chamado
    {
        public int Id { get; set; }
        public int? NumeroPessoal { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public List<AnexoChamado> Anexos { get; set; } = new();
        public SituacaoChamado Situacao { get; set; } = SituacaoChamado.Aberto;
        public PrioridadeChamado? Prioridade { get; set; }
        public int? CategoriaId { get; set; }
        public CategoriaChamado? Categoria { get; set; }
        public ImpactoChamado? Impacto { get; set; }
        public UrgenciaChamado? Urgencia { get; set; }
        public DateTimeOffset? DataAbertura { get; set; }
        public DateTimeOffset? DataResolucao { get; set; }
        public String? SolicitanteId { get; set; }
        public Usuario? Solicitante { get; set; }
        public string? ResponsavelId { get; set; }
        public Usuario? Responsavel { get; set; }
        public int? SetorId { get; set; }
        public Setor? Setor { get; set; }
    }
}

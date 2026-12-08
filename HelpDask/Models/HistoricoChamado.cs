using System.Text.Json;

namespace HelpDask.Models
{
    public class HistoricoChamado
    {
        public long Id { get; set; }
        public int ChamadoId { get; set; }
        public Chamado Chamado { get; set; } = null!;
        public string AutorId { get; set; } = string.Empty;
        public Usuario Autor { get; set; } = null!;
        public string AutorNome { get; set; } = string.Empty;
        public TipoEventoChamado Tipo { get; set; }
        public SituacaoChamado? SituacaoAnterior { get; set; }
        public SituacaoChamado? NovaSituacao { get; set; }
        public JsonElement? DadosClassificacao { get; set; }
        public DateTimeOffset DataRegistro { get; set; }
    }
}

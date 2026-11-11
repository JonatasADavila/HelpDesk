using System.ComponentModel.DataAnnotations;
using HelpDask.Models;

namespace HelpDask.Contracts
{
    public class AlterarSituacaoChamadoRequest
    {
        [EnumDataType(typeof(SituacaoChamado))]
        public SituacaoChamado SituacaoAtual { get; set; }

        [EnumDataType(typeof(SituacaoChamado))]
        public SituacaoChamado NovaSituacao { get; set; }
    }
}

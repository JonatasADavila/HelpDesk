using System.ComponentModel.DataAnnotations;
using HelpDask.Models;

namespace HelpDask.Contracts
{
    public class ClassificarChamadoRequest
    {
        public int? CategoriaId { get; set; }

        [Required(ErrorMessage = "Selecione o impacto.")]
        public ImpactoChamado? Impacto { get; set; }

        [Required(ErrorMessage = "Selecione a urgência.")]
        public UrgenciaChamado? Urgencia { get; set; }
    }
}
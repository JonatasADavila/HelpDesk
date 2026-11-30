using Microsoft.AspNetCore.Http;

namespace HelpDask.Contracts
{
    public class CriarChamadoComAnexosRequest : CriarChamadoRequest
    {
        public List<IFormFile> Arquivos { get; set; } = new();
    }
}

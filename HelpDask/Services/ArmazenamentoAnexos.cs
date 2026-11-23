using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace HelpDask.Services
{
    public class ArmazenamentoAnexos
    {
        public const int MaximoBytesPorArquivo = 10 * 1024 * 1024;

        private readonly string _pasta;
        private readonly ILogger<ArmazenamentoAnexos> _logger;

        public ArmazenamentoAnexos(
            IWebHostEnvironment ambiente,
            ILogger<ArmazenamentoAnexos> logger)
        {
            _pasta = Path.Combine(
                ambiente.ContentRootPath, "App_Data", "Anexos");

            _logger = logger;
        }

        private string Caminho(Guid id)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Identificador do anexo inválido.", nameof(id));

            return Path.Combine(_pasta, $"{id:N}.bin");
        }

        public async Task SalvarAsync(
            Guid id,
            ReadOnlyMemory<byte> conteudo,
            CancellationToken cancelamento = default)
        {
            var destino = Caminho(id); ;

            if (conteudo.Length == 0 ||
                conteudo.Length > MaximoBytesPorArquivo)
            {
                throw new ArgumentException(
                    "O arquivo deve ter entre 1 byte e 10MB.",
                    nameof(conteudo));
            }

            cancelamento.ThrowIfCancellationRequested();
            Directory.CreateDirectory(_pasta);

            var temporario = Path.Combine(
                _pasta, $"{id:N}. {Guid.NewGuid():N}.tmp");

            try
            {
                await using (var arquivo = new FileStream(
                    temporario,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    FileOptions.Asynchronous))
                {
                    await arquivo.WriteAsync(conteudo, cancelamento);
                    await arquivo.FlushAsync(cancelamento);
                }

                cancelamento.ThrowIfCancellationRequested();
                File.Move(temporario, destino, overwrite: false);
            }
            finally
            {
                try
                {
                    File.Delete(temporario);
                }
                catch (Exception falha) when (
                    falha is IOException or UnauthorizedAccessException)
                {
                    _logger.LogWarning(
                        falha,
                        "Não foi possível remover o arquivo temporário do anexo {AnexoId}.", id);
                }
            }
        }

        public FileStream? AbrirLeitura(Guid id)
        {
            try
            {
                return new FileStream(
                    Caminho(id),
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }

        public void Excluir(Guid id)
        {
            File.Delete(Caminho(id));
        }
    }
}

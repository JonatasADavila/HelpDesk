using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using System.Buffers.Binary;

namespace HelpDask.Services
{
    public sealed record AnexoPreparado(
        string NomeOriginal,
        string TipoConteudo,
        byte[] Conteudo,
        string Sha256);

    public static class ValidadorAnexos
    {
        public static async Task<List<AnexoPreparado>> PrepararAsync(
            IReadOnlyList<IFormFile>? arquivos,
            CancellationToken cancelamento = default,
            bool permitirMp3Anterior = false)
        {
            if (arquivos is null || arquivos.Count < 1 || arquivos.Count > 3)
                throw new InvalidDataException(
                    "Envie entre 1 e 3 arquivos por mensagem.");

            var preparados = new List<AnexoPreparado>();

            foreach (var arquivo in arquivos)
            {
                cancelamento.ThrowIfCancellationRequested();

                if (arquivo is null)
                    throw new InvalidDataException("Arquivo inválido.");

                var nome = (arquivo.FileName ?? string.Empty)
                    .Replace('\\', '/').Split('/').Last().Trim();

                if (nome.Length == 0 ||
                    nome.Length > 255 ||
                    nome.Any(char.IsControl))
                {
                    throw new InvalidDataException(
                        "O nome do arquivo deve ter entre 1 e 255 caracteres válidos.");
                }

                var extensao = Path.GetExtension(nome).ToLowerInvariant();

                var permitido = extensao is ".png" or ".jpg" or ".jpeg"
                     or ".pdf" or ".txt" or ".mp4" or ".exe";

                if (!permitido && !(permitirMp3Anterior && extensao == ".mp3"))
                    throw new InvalidDataException(
                        "Use arquivos PNG, JPG, JPEG, PDF, TXT, MP4 ou EXE.");
                var limite = ArmazenamentoAnexos.MaximoBytesPorArquivo;

                if (arquivo.Length <= 0 || arquivo.Length > limite)
                    throw new InvalidDataException(
                        "Cada arquivo deve ter entre 1 byte e 10 MB.");

                using var memoria = new MemoryStream();
                await using var origem = arquivo.OpenReadStream();
                var buffer = new byte[81920];
                int lidos;

                while ((lidos = await origem.ReadAsync(buffer, cancelamento)) > 0)
                {
                    if (memoria.Length + lidos > limite)
                        throw new InvalidDataException(
                            "Cada arquivo deve ter no máximo 10 MB.");

                    memoria.Write(buffer, 0, lidos);
                }

                if (memoria.Length != arquivo.Length)
                    throw new InvalidDataException(
                        "O tamanho recebido do arquivo é inválido.");

                var conteudo = memoria.ToArray();
                var tipo = IdentificarTipo(extensao, conteudo);
                var hash = Convert.ToHexString(SHA256.HashData(conteudo));

                preparados.Add(
                    new AnexoPreparado(nome, tipo, conteudo, hash));
            }

            return preparados;
        }

        private static bool EhMp4(byte[] conteudo)
        {
            var inicio = 0;

            while (inicio <= conteudo.Length - 8)
            {
                ulong tamanho = BinaryPrimitives.ReadUInt32BigEndian(
                    conteudo.AsSpan(inicio, 4));

                var cabecalho = 8;

                if(tamanho == 1)
                {
                    if (conteudo.Length - inicio < 16) return false;

                    tamanho = BinaryPrimitives.ReadUInt64BigEndian(
                        conteudo.AsSpan(inicio + 8, 8));

                    cabecalho = 16;
                }

                if (tamanho < (ulong)cabecalho ||
                    tamanho > (ulong)(conteudo.Length - inicio))
                    return false;

                var tipo = Encoding.ASCII.GetString(conteudo, inicio + 4, 4);
                var fim = inicio + (int)tamanho;

                if (tipo == "ftyp")
                {
                    if (tamanho < (ulong)(cabecalho + 8) ||
                        (tamanho - (ulong)cabecalho - 8) % 4 != 0)
                        return false;

                    var primeiraMarca = inicio + cabecalho;

                    for (var posicao = primeiraMarca; posicao < fim; posicao += 4)
                    {
                        if (posicao == primeiraMarca + 4) continue;

                        var marca = Encoding.ASCII.GetString(
                            conteudo, posicao, 4);

                        if (marca is "isom" or "iso2" or "iso3" or "iso4"
                            or "iso5" or "iso6" or "iso7" or "iso8" or "iso9"
                            or "mp41" or "mp42" or "avc1" or "dash"
                            or "M4V " or "MSNV")
                            return true;
                    }

                    return false;
                }

                if (tipo is not ("free" or "skip" or "wide")) return false;

                inicio = fim;
            }

            return false;
        }

        private static bool EhMp3(byte[] conteudo)
        {
            var inicio = 0;

            if (conteudo.AsSpan().StartsWith(new byte[] { 73, 68, 51 }))
            {
                if (conteudo.Length < 10 ||
                    conteudo[3] < 2 || conteudo[3] > 4 ||
                    conteudo[4] == 255 ||
                    conteudo[6] >= 128 || conteudo[7] >= 128 ||
                    conteudo[8] >= 128 || conteudo[9] >= 128)
                    return false;

                inicio = 10 +
                    (conteudo[6] << 21) +
                    (conteudo[7] << 14) +
                    (conteudo[8] << 7) +
                    conteudo[9];

                if (conteudo[3] == 4 && (conteudo[5] & 16) != 0)
                    inicio += 10;
            }

            if (inicio > conteudo.Length - 4 ||
                conteudo[inicio] != 255 ||
                (conteudo[inicio + 1] & 224) != 224)
                return false;

            var versao = (conteudo[inicio + 1] >> 3) & 3;
            var camada = (conteudo[inicio + 1] >> 1) & 3;
            var indiceTaxa = conteudo[inicio + 2] >> 4;
            var indiceFrequencia = (conteudo[inicio + 2] >> 2) & 3;

            if (versao == 1 ||
                camada != 1 ||
                indiceTaxa == 15 ||
                indiceFrequencia == 3 ||
                (conteudo[inicio + 3] & 3) == 2)
                return false;

            if (indiceTaxa == 0)
                return conteudo.Length - inicio > 4;

            int[] taxasMpeg1 =
                { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 };

            int[] taxasMpeg2 =
                { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160 };

            int[] frequencias = { 44100, 48000, 32000 };

            var taxa = versao == 3
                ? taxasMpeg1[indiceTaxa]
                : taxasMpeg2[indiceTaxa];

            var divisor = versao == 3 ? 1 : versao == 2 ? 2 : 4;
            var frequencia = frequencias[indiceFrequencia] / divisor;
            var preenchimento = (conteudo[inicio + 2] >> 1) & 1;

            var tamanho =
                (versao == 3 ? 144000 : 72000) * taxa / frequencia +
                preenchimento;

            return tamanho <= conteudo.Length - inicio;
        }

        private static bool EhExe(byte[] conteudo)
        {
            if (conteudo.Length < 64 ||
               conteudo[0] != 77 || conteudo[1] != 90)
                return false;

            var inicio = BinaryPrimitives.ReadInt32LittleEndian(
                conteudo.AsSpan(60, 4));

            if (inicio < 64 || inicio > conteudo.Length - 26)
                return false;

            if (BinaryPrimitives.ReadUInt32LittleEndian(
                conteudo.AsSpan(inicio, 4)) != 0x00004550)
                return false;

            var secoes = BinaryPrimitives.ReadUInt16LittleEndian(
                conteudo.AsSpan(inicio + 6, 2));

            var caracteristicas = BinaryPrimitives.ReadUInt16LittleEndian(
                conteudo.AsSpan(inicio + 22, 2));

            var tamanhoCabecalho = BinaryPrimitives.ReadUInt16LittleEndian(
                conteudo.AsSpan(inicio + 20, 2));

            var formato = BinaryPrimitives.ReadUInt16LittleEndian(
                conteudo.AsSpan(inicio + 24, 2));

            var minimo = formato == 0x10b
                ? 96
                : formato == 0x20b ? 112 : int.MaxValue;

            return secoes >= 1 && secoes <= 96
                && (caracteristicas & 2) != 0
                && (caracteristicas & 0x2000) == 0
                && tamanhoCabecalho >= minimo
                && (long)inicio + 24 + tamanhoCabecalho +
                    40L * secoes <= conteudo.Length;
        }
        private static string IdentificarTipo(
            string extensao,
            byte[] conteudo)
        {
            if (extensao == ".mp4" && EhMp4(conteudo))
                return "video/mp4";

            if (extensao == ".mp3" && EhMp3(conteudo))
                return "audio/mpeg";

            if (extensao == ".exe" && EhExe(conteudo))
                return "application/vnd.microsoft.portable-executable";

            if (extensao == ".png" && conteudo.AsSpan().StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                return "image/png";

            if ((extensao is ".jpg" or ".jpeg") &&
                conteudo.Length >= 3 &&
                conteudo[0] == 255 &&
                conteudo[1] == 216 &&
                conteudo[2] == 255)
                return "image/jpeg";

            if (extensao == ".pdf" && conteudo.AsSpan().StartsWith(
                Encoding.ASCII.GetBytes("%PDF-")))
                return "application/pdf";

            if (extensao == ".txt")
            {
                string texto;

                try
                {
                    texto = new UTF8Encoding(false, true)
                        .GetString(conteudo);
                }
                catch (DecoderFallbackException)
                {
                    throw new InvalidDataException(
                        "O arquivo TXT deve usar a codificação UTF-8.");
                }

                if (texto.Any(letra =>
                    char.IsControl(letra) &&
                    letra != '\r' &&
                    letra != '\n' &&
                    letra != '\t'))
                {
                    throw new InvalidDataException(
                        "O arquivo TXT contém dados binários inválidos.");
                }

                return "text/plain";
            }

            throw new InvalidDataException(
                "O conteúdo do arquivo não corresponde à extensão informada.");
        }
    }
}
using HelpDask.Models;

namespace HelpDask.Services
{
    public sealed record TemposAtendimento(
        double MinutosCorridos,
        double MinutosUteis,
        double MinutosSemEspera);

    public static class CalculadoraTempoAtendimento
    {
        // No Windows, este é o nome equivalente do fuso de Brasília.
        public static TimeZoneInfo FusoBrasilia { get; } =
            TimeZoneInfo.TryFindSystemTimeZoneById("America/Sao_Paulo", out var fuso)
                ? fuso
                : TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");

        public static TemposAtendimento Calcular(
            DateTimeOffset abertura,
            DateTimeOffset fim,
            IEnumerable<HistoricoChamado> historico)
        {
            if (fim <= abertura)
                return new TemposAtendimento(0, 0, 0);

            var tempoCorrido = fim - abertura;
            var espera = TimeSpan.Zero;
            DateTimeOffset? inicioEspera = null;

            var mudancas = historico
                .Where(evento => evento.Tipo == TipoEventoChamado.AlteracaoSituacao
                    && evento.DataRegistro >= abertura
                    && evento.DataRegistro <= fim)
                .OrderBy(evento => evento.DataRegistro)
                .ThenBy(evento => evento.Id);

            foreach (var mudanca in mudancas)
            {
                if (mudanca.NovaSituacao == SituacaoChamado.AguardandoFuncionario)
                {
                    inicioEspera ??= mudanca.DataRegistro;
                }
                else if (inicioEspera is DateTimeOffset inicio)
                {
                    espera += mudanca.DataRegistro - inicio;
                    inicioEspera = null;
                }
            }

            if (inicioEspera is DateTimeOffset esperaEmAndamento)
                espera += fim - esperaEmAndamento;

            return new TemposAtendimento(
                tempoCorrido.TotalMinutes,
                CalcularTempoUtil(abertura, fim).TotalMinutes,
                (tempoCorrido - espera).TotalMinutes);
        }

        private static TimeSpan CalcularTempoUtil(
            DateTimeOffset abertura,
            DateTimeOffset fim)
        {
            var primeiroDia = DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTime(abertura, FusoBrasilia).DateTime);
            var ultimoDia = DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTime(fim, FusoBrasilia).DateTime);

            var total = TimeSpan.Zero;

            for (var dia = primeiroDia; dia <= ultimoDia; dia = dia.AddDays(1))
            {
                if (dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                var inicioExpediente = ConverterParaUtc(dia, 9);
                var fimExpediente = ConverterParaUtc(dia, 18);

                var inicioUtil = abertura > inicioExpediente ? abertura : inicioExpediente;
                var fimUtil = fim < fimExpediente ? fim : fimExpediente;

                if (fimUtil > inicioUtil)
                    total += fimUtil - inicioUtil;
            }

            return total;
        }

        private static DateTimeOffset ConverterParaUtc(DateOnly dia, int hora)
        {
            var horarioLocal = dia.ToDateTime(new TimeOnly(hora, 0));
            return new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(horarioLocal, FusoBrasilia));
        }
    }
}
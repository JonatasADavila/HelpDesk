using HelpDask.Data;
using HelpDask.Security;
using HelpDask.Services;
using HelpDask.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Controllers;

[ApiController]
[Route("api/contas/{id}/estatisticas")]
[Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
public class EstatisticasContaController(HelpDaskContext contexto) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter(string id, DateOnly? inicio, DateOnly? fim, CancellationToken cancelamento)
    {
        var fuso = CalculadoraTempoAtendimento.FusoBrasilia;
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, fuso).DateTime);
        var de = inicio ?? hoje.AddDays(-29);
        var ate = fim ?? hoje;

        if (de > ate || ate > hoje || ate.DayNumber - de.DayNumber >= 366)
            return BadRequest(new { mensagem = "Selecione até 366 dias, sem datas futuras." });

        var conta = await contexto.Users.AsNoTracking()
            .Where(pessoa => pessoa.Id == id)
            .Select(pessoa => new { pessoa.SetorId, Setor = pessoa.Setor == null ? null : pessoa.Setor.Nome })
            .SingleOrDefaultAsync(cancelamento);

        if (conta is null) return NotFound();
        if (conta.SetorId is null) return Ok(new { Inicio = de, Fim = ate, Setor = (string?)null });

        var integrantes = contexto.Users.AsNoTracking().Where(pessoa => pessoa.SetorId == conta.SetorId);
        var pessoas = await integrantes.OrderBy(pessoa => pessoa.NomeCompleto).ThenBy(pessoa => pessoa.Id)
            .Select(pessoa => new { pessoa.Id, pessoa.NomeCompleto })
            .ToListAsync(cancelamento);

        DateTimeOffset inicioUtc = TimeZoneInfo.ConvertTimeToUtc(de.ToDateTime(TimeOnly.MinValue), fuso);
        DateTimeOffset fimUtc = TimeZoneInfo.ConvertTimeToUtc(ate.AddDays(1).ToDateTime(TimeOnly.MinValue), fuso);

        var aberturas =
            from chamado in contexto.Chamados.AsNoTracking()
            join pessoa in integrantes on chamado.SolicitanteId equals pessoa.Id
            where chamado.DataAbertura >= inicioUtc && chamado.DataAbertura < fimUtc
            select new { pessoa.Id, Data = chamado.DataAbertura!.Value, chamado.Prioridade };

        var contagens = new Dictionary<(string ContaId, DateOnly Dia, PrioridadeChamado? Prioridade), int>();

        await foreach (var abertura in aberturas.AsAsyncEnumerable().WithCancellation(cancelamento))
        {
            var dia = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(abertura.Data, fuso).DateTime);
            var chave = (abertura.Id, dia, abertura.Prioridade);
            contagens[chave] = contagens.GetValueOrDefault(chave) + 1;
        }

        var porDia = contagens.Select(item => new
        {
            item.Key.ContaId,
            item.Key.Dia,
            item.Key.Prioridade,
            Abertos = item.Value
        });
        var totais = contagens.GroupBy(item => item.Key.ContaId)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(item => item.Value));

        return Ok(new
        {
            Inicio = de,
            Fim = ate,
            conta.Setor,
            Pessoas = pessoas.Select(pessoa => new
            {
                pessoa.Id,
                pessoa.NomeCompleto,
                Total = totais.GetValueOrDefault(pessoa.Id)
            }),
            PorDia = porDia
        });
    }
}

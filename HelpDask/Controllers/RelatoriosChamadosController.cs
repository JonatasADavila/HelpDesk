using HelpDask.Data;
using HelpDask.Models;
using HelpDask.Security;
using HelpDask.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/relatorios/chamados")]
    [Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
    public class RelatoriosChamadosController : ControllerBase
    {
        private readonly HelpDaskContext _context;

        public RelatoriosChamadosController(HelpDaskContext context)
        {
            _context = context;
        }

        private sealed record Ponto(
            DateOnly Dia,
            int? SetorId,
            string? SetorNome,
            PrioridadeChamado? Prioridade,
            bool Fechado,
            TemposAtendimento? Tempos);

        [HttpGet("filtros")]
        public async Task<IActionResult> ListarFiltros()
        {
            var cancelamento = HttpContext.RequestAborted;

            var setores = await _context.Setores
                .AsNoTracking()
                .OrderBy(item => item.Nome)
                .ThenBy(item => item.Id)
                .Select(item => new { item.Id, item.Nome })
                .ToListAsync(cancelamento);

            var categorias = await _context.CategoriasChamados
                .AsNoTracking()
                .OrderBy(item => item.Nome == "Outros")
                .ThenBy(item => item.Nome)
                .ThenBy(item => item.Id)
                .Select(item => new { item.Id, item.Nome })
                .ToListAsync(cancelamento);

            return Ok(new { Setores = setores, Categorias = categorias });
        }

        [HttpGet]
        public async Task<IActionResult> Obter(
            [FromQuery] DateOnly? inicio = null,
            [FromQuery] DateOnly? fim = null,
            [FromQuery] int? setorId = null,
            [FromQuery] int? categoriaId = null,
            [FromQuery] PrioridadeChamado? prioridade = null)
        {
            var fuso = CalculadoraTempoAtendimento.FusoBrasilia;
            var hoje = DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, fuso).DateTime);

            var de = inicio ?? hoje.AddDays(-29);
            var ate = fim ?? hoje;

            if (de > ate || ate > hoje || ate.DayNumber - de.DayNumber >= 366)
            {
                return BadRequest(new
                {
                    mensagem = "Selecione um período de até 366 dias, sem datas futuras."
                });
            }

            if (setorId is < 0 || categoriaId is < 0 ||
                (prioridade.HasValue && !Enum.IsDefined(prioridade.Value)))
            {
                return BadRequest(new { mensagem = "Confira os filtros do relatório." });
            }

            var inicioUtc = InicioDoDiaUtc(de, fuso);
            var fimUtc = InicioDoDiaUtc(ate.AddDays(1), fuso);
            var cancelamento = HttpContext.RequestAborted;
            var chamados = _context.Chamados.AsNoTracking();

            if (setorId.HasValue)
            {
                int? filtroSetor = setorId.Value == 0 ? null : setorId.Value;
                chamados = chamados.Where(chamado => chamado.SetorId == filtroSetor);
            }

            if (categoriaId.HasValue)
            {
                int? filtroCategoria = categoriaId.Value == 0 ? null : categoriaId.Value;
                chamados = chamados.Where(chamado => chamado.CategoriaId == filtroCategoria);
            }

            if (prioridade.HasValue)
                chamados = chamados.Where(chamado => chamado.Prioridade == prioridade.Value);

            var aberturas = await chamados
                .Where(chamado => chamado.DataAbertura >= inicioUtc
                    && chamado.DataAbertura < fimUtc)
                .Select(chamado => new
                {
                    Data = chamado.DataAbertura!.Value,
                    chamado.SetorId,
                    SetorNome = chamado.Setor != null ? chamado.Setor.Nome : null,
                    chamado.Prioridade,
                    chamado.Situacao
                })
                .ToListAsync(cancelamento);

            var fechamentosConsulta =
                from evento in _context.HistoricosChamados.AsNoTracking()
                join chamado in chamados on evento.ChamadoId equals chamado.Id
                where evento.Tipo == TipoEventoChamado.AlteracaoSituacao
                    && evento.NovaSituacao == SituacaoChamado.Fechado
                    && evento.DataRegistro >= inicioUtc
                    && evento.DataRegistro < fimUtc
                select new
                {
                    evento.ChamadoId,
                    Data = evento.DataRegistro,
                    chamado.DataAbertura,
                    chamado.SetorId,
                    SetorNome = chamado.Setor != null ? chamado.Setor.Nome : null,
                    chamado.Prioridade
                };

            var fechamentos = await fechamentosConsulta.ToListAsync(cancelamento);
            var idsFechados = fechamentosConsulta.Select(evento => evento.ChamadoId);

            var historicos = await _context.HistoricosChamados.AsNoTracking()
                .Where(evento => evento.Tipo == TipoEventoChamado.AlteracaoSituacao
                    && idsFechados.Contains(evento.ChamadoId))
                .Select(evento => new HistoricoChamado
                {
                    Id = evento.Id,
                    ChamadoId = evento.ChamadoId,
                    Tipo = evento.Tipo,
                    NovaSituacao = evento.NovaSituacao,
                    DataRegistro = evento.DataRegistro
                })
                .ToListAsync(cancelamento);

            var historicoPorChamado = historicos.ToLookup(evento => evento.ChamadoId);

            var pontos = aberturas.Select(item => new Ponto(
                    DiaLocal(item.Data, fuso),
                    item.SetorId, item.SetorNome, item.Prioridade, false, null))
                .Concat(fechamentos.Select(item => new Ponto(
                    DiaLocal(item.Data, fuso),
                    item.SetorId, item.SetorNome, item.Prioridade, true,
                    item.DataAbertura is DateTimeOffset abertura && abertura <= item.Data
                        ? CalculadoraTempoAtendimento.Calcular(
                            abertura, item.Data, historicoPorChamado[item.ChamadoId])
                        : null)))
                .ToList();

            var duracoes = pontos
                .Select(ponto => ponto.Tempos)
                .OfType<TemposAtendimento>()
                .ToList();

            var porDia = pontos
                .GroupBy(ponto => new { ponto.Dia, ponto.SetorId, ponto.SetorNome, ponto.Prioridade })
                .OrderBy(grupo => grupo.Key.Dia)
                .ThenBy(grupo => grupo.Key.SetorId)
                .ThenBy(grupo => grupo.Key.Prioridade)
                .Select(grupo => new
                {
                    grupo.Key.Dia,
                    grupo.Key.SetorId,
                    grupo.Key.SetorNome,
                    grupo.Key.Prioridade,
                    Abertos = grupo.Count(ponto => !ponto.Fechado),
                    Fechados = grupo.Count(ponto => ponto.Fechado),
                    ComDuracao = grupo.Count(ponto => ponto.Tempos != null),
                    SomaMinutosCorridos = grupo.Sum(ponto => ponto.Tempos?.MinutosCorridos ?? 0),
                    SomaMinutosUteis = grupo.Sum(ponto => ponto.Tempos?.MinutosUteis ?? 0),
                    SomaMinutosSemEspera = grupo.Sum(ponto => ponto.Tempos?.MinutosSemEspera ?? 0)
                })
                .ToList();

            return Ok(new
            {
                Inicio = de,
                Fim = ate,
                Resumo = new
                {
                    Abertos = aberturas.Count,
                    Fechados = fechamentos.Count,
                    AindaNaoFechados = aberturas.Count(
                        item => item.Situacao != SituacaoChamado.Fechado),
                    ComDuracao = duracoes.Count,
                    MediaMinutosCorridos = duracoes.Select(item => (double?)item.MinutosCorridos).Average(),
                    MediaMinutosUteis = duracoes.Select(item => (double?)item.MinutosUteis).Average(),
                    MediaMinutosSemEspera = duracoes.Select(item => (double?)item.MinutosSemEspera).Average()
                },
                PorDia = porDia
            });
        }

        private static DateTimeOffset InicioDoDiaUtc(DateOnly dia, TimeZoneInfo fuso)
        {
            return new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue), fuso));
        }

        private static DateOnly DiaLocal(DateTimeOffset data, TimeZoneInfo fuso)
        {
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(data, fuso).DateTime);
        }
    }
}
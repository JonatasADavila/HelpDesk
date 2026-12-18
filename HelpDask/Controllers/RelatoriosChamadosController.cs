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

        private sealed record FuncionarioDoSetor(string Id, string Nome, int Total);
        private sealed record AberturasDoSetor(int? Id, string Nome, IReadOnlyList<FuncionarioDoSetor> Funcionarios);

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
            var chamados = FiltrarChamados(categoriaId, prioridade);

            var aberturasConsulta = chamados
                .Where(chamado => chamado.DataAbertura >= inicioUtc
                    && chamado.DataAbertura < fimUtc);

            // A distribuição usa o setor atual do funcionário. A série mantém o setor do chamado.
            var aberturasPorFuncionario = await ListarAberturasPorFuncionario(
                aberturasConsulta, setorId, cancelamento);

            if (setorId.HasValue)
            {
                int? filtroSetor = setorId.Value == 0 ? null : setorId.Value;
                chamados = chamados.Where(chamado => chamado.SetorId == filtroSetor);
                aberturasConsulta = aberturasConsulta.Where(chamado => chamado.SetorId == filtroSetor);
            }

            var aberturas = await aberturasConsulta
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
                PorDia = porDia,
                AberturasPorFuncionario = aberturasPorFuncionario
            });
        }

        [HttpGet("funcionarios")]
        public async Task<IActionResult> ObterAberturasPorFuncionario(
            [FromQuery] int? setorId, [FromQuery] DateOnly inicio, [FromQuery] DateOnly fim,
            [FromQuery] int? categoriaId = null, [FromQuery] PrioridadeChamado? prioridade = null)
        {
            var fuso = CalculadoraTempoAtendimento.FusoBrasilia;
            var hoje = DiaLocal(DateTimeOffset.UtcNow, fuso);

            if (inicio == default || inicio > fim || fim > hoje || fim.DayNumber - inicio.DayNumber >= 366)
                return BadRequest(new { mensagem = "Selecione um período de até 366 dias, sem datas futuras." });

            if (setorId is null or < 0 || categoriaId is < 0 ||
                (prioridade.HasValue && !Enum.IsDefined(prioridade.Value)))
                return BadRequest(new { mensagem = "Confira os filtros do relatório." });

            var inicioUtc = InicioDoDiaUtc(inicio, fuso);
            var fimUtc = InicioDoDiaUtc(fim.AddDays(1), fuso);
            var aberturas =
                from chamado in FiltrarChamados(categoriaId, prioridade)
                join pessoa in Funcionarios(setorId) on chamado.SolicitanteId equals pessoa.Id
                where chamado.DataAbertura >= inicioUtc && chamado.DataAbertura < fimUtc
                select new { ContaId = pessoa.Id, Data = chamado.DataAbertura!.Value, chamado.Prioridade };

            var contagens = new Dictionary<(string ContaId, DateOnly Dia, PrioridadeChamado? Prioridade), int>();
            await foreach (var abertura in aberturas.AsAsyncEnumerable().WithCancellation(HttpContext.RequestAborted))
            {
                var chave = (abertura.ContaId, DiaLocal(abertura.Data, fuso), abertura.Prioridade);
                contagens[chave] = contagens.GetValueOrDefault(chave) + 1;
            }

            return Ok(new
            {
                Inicio = inicio,
                Fim = fim,
                PorDia = contagens.Select(item => new
                {
                    item.Key.ContaId,
                    item.Key.Dia,
                    item.Key.Prioridade,
                    Abertos = item.Value
                })
            });
        }

        private IQueryable<Chamado> FiltrarChamados(int? categoriaId, PrioridadeChamado? prioridade)
        {
            var chamados = _context.Chamados.AsNoTracking();
            if (categoriaId.HasValue)
            {
                int? filtroCategoria = categoriaId.Value == 0 ? null : categoriaId.Value;
                chamados = chamados.Where(chamado => chamado.CategoriaId == filtroCategoria);
            }

            if (prioridade.HasValue)
                chamados = chamados.Where(chamado => chamado.Prioridade == prioridade.Value);

            return chamados;
        }

        private IQueryable<Usuario> Funcionarios(int? setorId)
        {
            var perfilFuncionario = PerfisAcesso.Funcionario.ToUpperInvariant();
            var funcionarios =
                from pessoa in _context.Users.AsNoTracking()
                where (
                    from vinculo in _context.UserRoles
                    join perfil in _context.Roles on vinculo.RoleId equals perfil.Id
                    where vinculo.UserId == pessoa.Id && perfil.NormalizedName == perfilFuncionario
                    select vinculo
                ).Any()
                select pessoa;

            if (setorId.HasValue)
            {
                int? filtroSetor = setorId.Value == 0 ? null : setorId.Value;
                funcionarios = funcionarios.Where(pessoa => pessoa.SetorId == filtroSetor);
            }

            return funcionarios;
        }

        private async Task<List<AberturasDoSetor>> ListarAberturasPorFuncionario(
            IQueryable<Chamado> aberturas, int? setorId, CancellationToken cancelamento)
        {
            var funcionarios = Funcionarios(setorId);
            var totais = aberturas
                .Where(chamado => chamado.SolicitanteId != null)
                .GroupBy(chamado => chamado.SolicitanteId)
                .Select(grupo => new { Id = grupo.Key, Total = grupo.Count() });

            var equipe = await (
                from pessoa in funcionarios
                join total in totais on pessoa.Id equals total.Id into contagens
                from contagem in contagens.DefaultIfEmpty()
                orderby pessoa.NomeCompleto, pessoa.Id
                select new
                {
                    pessoa.SetorId,
                    Funcionario = new FuncionarioDoSetor(
                        pessoa.Id, pessoa.NomeCompleto, (int?)contagem.Total ?? 0)
                }
            ).ToListAsync(cancelamento);

            var porSetor = equipe.ToLookup(item => item.SetorId, item => item.Funcionario);
            var setores = await _context.Setores.AsNoTracking()
                .Where(setor => setorId == null || setor.Id == setorId)
                .OrderBy(setor => setor.Nome)
                .ThenBy(setor => setor.Id)
                .Select(setor => new { setor.Id, setor.Nome })
                .ToListAsync(cancelamento);

            var resultado = setores
                .Select(setor => new AberturasDoSetor(setor.Id, setor.Nome, porSetor[setor.Id].ToList()))
                .ToList();

            if (porSetor.Contains(null) || setorId == 0)
                resultado.Add(new AberturasDoSetor(null, "Sem setor", porSetor[null].ToList()));

            return resultado;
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

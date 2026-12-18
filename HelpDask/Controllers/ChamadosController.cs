using HelpDask.Contracts;
using HelpDask.Data;
using HelpDask.Migrations;
using HelpDask.Models;
using HelpDask.Security;
using HelpDask.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/chamados")]
    [Authorize(Roles =
        PerfisAcesso.Principal + "," +
        PerfisAcesso.Administrador + "," +
        PerfisAcesso.Funcionario)]
    public class ChamadosController : ControllerBase
    {
        private readonly HelpDaskContext _context;
        private readonly CriacaoChamadoService _criacao;

        public ChamadosController(
            HelpDaskContext context,
            CriacaoChamadoService criacao)
        {
            _context = context;
            _criacao = criacao;
        }

        private async Task<string?> ObterNomeAutorHistoricoAsync(string usuarioId)
        {
            var usuario = await _context.Users.AsNoTracking()
                .Where(item => item.Id == usuarioId)
                .Select(item => new { item.NomeCompleto })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (usuario is null) return null;

            return string.IsNullOrWhiteSpace(usuario.NomeCompleto)
                ? "Usuário"
                : usuario.NomeCompleto.Trim();
        }

        private bool ExibirProtocoloGeral()
        {
            return User.IsInRole(PerfisAcesso.Principal)
                || User.IsInRole(PerfisAcesso.Administrador);
        }

        private IQueryable<Chamado> ChamadosVisiveis(
            bool somenteMeus = false)
        {
            var consulta = _context.Chamados.AsNoTracking();

            if (!somenteMeus && ExibirProtocoloGeral())
            {
                return consulta;
            }

            var solicitanteId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(solicitanteId))
            {
                return consulta.Where(chamado => false);
            }

            return consulta.Where(chamado =>
                chamado.SolicitanteId == solicitanteId);
        }

        [HttpGet("categorias")]
        public async Task<IActionResult> ListarCategorias()
        {
            var categorias = await _context.CategoriasChamados
                .AsNoTracking()
                .OrderBy(categoria => categoria.Nome == "Outros")
                .ThenBy(categoria => categoria.Nome)
                .ThenBy(categoria => categoria.Id)
                .Select(categoria => new { categoria.Id, categoria.Nome })
                .ToListAsync(HttpContext.RequestAborted);

            return Ok(categorias);
        }

        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] bool meus = false,
            [FromQuery] int? pagina = null,
            [FromQuery] int tamanhoPagina = 20,
            [FromQuery] string? busca = null,
            [FromQuery] SituacaoChamado? situacao = null,
            [FromQuery] int? categoriaId = null,
            [FromQuery] string? solicitanteId = null)
        {
            if (meus && User.IsInRole(PerfisAcesso.Principal))
            {
                return Forbid();
            }

            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var administrador = ExibirProtocoloGeral();
            if (solicitanteId is not null && (!administrador || meus))
                return Forbid();

            var exibirProtocoloGeral = !meus && administrador;

            if (pagina is < 1 || tamanhoPagina is not (10 or 20 or 50))
                return BadRequest(new { mensagem = "Página ou tamanho de página inválido." });

            if (situacao.HasValue && !Enum.IsDefined(situacao.Value))
                return BadRequest(new { mensagem = "Situação inválida." });

            if (categoriaId is < 0)
                return BadRequest(new { mensagem = "Categoria inválida." });

            var termo = busca?.Trim() ?? string.Empty;
            if (termo.Length > 100)
                return BadRequest(new { mensagem = "A busca deve ter até 100 caracteres." });

            var filtrados = ChamadosVisiveis(meus);

            if (solicitanteId is not null)
                filtrados = filtrados.Where(chamado => chamado.SolicitanteId == solicitanteId);

            if (termo.Length > 0)
            {
                var textoEscapado = termo
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_");
                var padrao = $"%{textoEscapado}%";

                filtrados = filtrados.Where(chamado =>
                    EF.Functions.ILike(chamado.Titulo, padrao, "\\") ||
                    (exibirProtocoloGeral
                        ? chamado.Id.ToString().Contains(termo)
                        : chamado.NumeroPessoal.HasValue &&
                          chamado.NumeroPessoal.Value.ToString().Contains(termo)));
            }

            if (situacao.HasValue)
                filtrados = filtrados.Where(chamado => chamado.Situacao == situacao.Value);

            if (categoriaId.HasValue)
            {
                int? categoria = categoriaId.Value == 0 ? null : categoriaId.Value;
                filtrados = filtrados.Where(chamado => chamado.CategoriaId == categoria);
            }

            var total = 0;
            var totalPaginas = 1;
            var paginaAtual = 1;
            var tamanhoConsulta = pagina.HasValue ? tamanhoPagina : 50;

            if (pagina.HasValue)
            {
                total = await filtrados.CountAsync(HttpContext.RequestAborted);
                totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)tamanhoPagina));
                paginaAtual = Math.Min(pagina.Value, totalPaginas);
            }

            var paginaDeChamados = filtrados
                .OrderByDescending(chamado => chamado.Id)
                .Skip((paginaAtual - 1) * tamanhoConsulta)
                .Take(tamanhoConsulta);

            var consulta =
                from chamado in paginaDeChamados

                from leitura in _context.Set<LeituraChamado>()
                    .Where(item =>
                        item.ChamadoId == chamado.Id
                        && item.UsuarioId == usuarioId)
                    .DefaultIfEmpty()

                select new
                {
                    chamado.Id,
                    chamado.NumeroPessoal,

                    SolicitanteNome = chamado.Solicitante != null
                        ? chamado.Solicitante.NomeCompleto
                        : null,

                    SetorNome = chamado.Setor != null
                        ? chamado.Setor.Nome
                        : null,

                    chamado.Prioridade,
                    chamado.CategoriaId,
                    CategoriaNome = chamado.Categoria != null
                        ? chamado.Categoria.Nome
                        : null,
                    chamado.Impacto,
                    chamado.Urgencia,

                    ResponsavelNome = chamado.Responsavel != null
                        ? chamado.Responsavel.NomeCompleto
                        : null,

                    PossuiResponsavel = chamado.ResponsavelId != null,

                    SouResponsavel = chamado.ResponsavelId != null
                        && chamado.ResponsavelId == usuarioId,

                    chamado.DataResolucao,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,
                    chamado.Situacao,
                    chamado.DataAbertura,

                    MensagensNaoLidas = _context.MensagensChamados.Count(
                        mensagem =>
                            mensagem.ChamadoId == chamado.Id
                            && mensagem.AutorId != usuarioId
                            && (
                                (!mensagem.NotaInterna
                                    && mensagem.Id > (leitura == null
                                        ? 0L
                                        : leitura.UltimaMensagemPublicaId))
                                ||
                                (administrador
                                    && mensagem.NotaInterna
                                    && mensagem.Id > (leitura == null
                                        ? 0L
                                        : leitura.UltimaNotaInternaId))
                            ))
                };

            var chamados = await consulta
                .OrderByDescending(item => item.Id)
                .ToListAsync(HttpContext.RequestAborted);

            if (!pagina.HasValue)
                return Ok(chamados);

            return Ok(new
            {
                Itens = chamados,
                Total = total,
                Pagina = paginaAtual,
                TamanhoPagina = tamanhoPagina,
                TotalPaginas = totalPaginas
            });
        }

        [HttpGet("{id:int}/anexos/{anexoId:guid}")]
        public async Task<IActionResult> BaixarAnexoChamado(
            int id,
            Guid anexoId,
            [FromServices] ArmazenamentoAnexos armazenamento,
            [FromQuery] bool meus = false)
        {
            if (meus && User.IsInRole(PerfisAcesso.Principal))
                return Forbid();

            var anexo = await ChamadosVisiveis(meus)
                .Where(chamado => chamado.Id == id)
                .SelectMany(chamado => chamado.Anexos)
                .Where(item => item.Id == anexoId)
                .Select(item => new { item.Id, item.NomeOriginal, item.TipoConteudo })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (anexo is null) return NotFound();

            var arquivo = armazenamento.AbrirLeitura(anexo.Id);
            if (arquivo is null) return NotFound();

            Response.Headers.CacheControl = "private, no-store";
            Response.Headers["X-Content-Type-Options"] = "nosniff";

            return File(arquivo, anexo.TipoConteudo, anexo.NomeOriginal,
                enableRangeProcessing: false);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObterPorId(
            int id,
            [FromQuery] bool meus = false)
        {
            if (meus && User.IsInRole(PerfisAcesso.Principal))
            {
                return Forbid();
            }

            var exibirProtocoloGeral =
                !meus && ExibirProtocoloGeral();

            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var chamado = await ChamadosVisiveis(meus)
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.Id,
                    chamado.NumeroPessoal,

                    SolicitanteNome = chamado.Solicitante != null
                        ? chamado.Solicitante.NomeCompleto
                        : null,

                    SetorNome = chamado.Setor != null
                        ? chamado.Setor.Nome
                        : null,

                    chamado.Prioridade,
                    chamado.CategoriaId,
                    CategoriaNome = chamado.Categoria != null
                        ? chamado.Categoria.Nome
                        : null,
                    chamado.Impacto,
                    chamado.Urgencia,

                    ResponsavelNome = chamado.Responsavel != null
                        ? chamado.Responsavel.NomeCompleto
                        : null,

                    PossuiResponsavel = chamado.ResponsavelId != null,

                    SouResponsavel = chamado.ResponsavelId != null
                        && chamado.ResponsavelId == usuarioId,

                    chamado.DataResolucao,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,

                    Anexos = chamado.Anexos
                        .OrderBy(anexo => anexo.Ordem)
                        .Select(anexo => new
                        {
                            anexo.Id,
                            anexo.NomeOriginal,
                            anexo.TipoConteudo,
                            anexo.TamanhoBytes
                        })
                        .ToList(),

                    chamado.Situacao,
                    chamado.DataAbertura
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (chamado is null)
            {
                return NotFound();
            }

            return Ok(chamado);
        }

        [HttpPatch("{id:int}/responsavel")]
        [Authorize(Roles =
            PerfisAcesso.Principal + "," +
            PerfisAcesso.Administrador)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AtribuirAMim(int id)
        {
            var usuarioId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var autorNome = await ObterNomeAutorHistoricoAsync(usuarioId);

            if (autorNome is null)
            {
                return Unauthorized();
            }

            await using var transacao = await _context.Database
       .BeginTransactionAsync(HttpContext.RequestAborted);

            var quantidade = await ChamadosVisiveis()
                .Where(chamado =>
                    chamado.Id == id
                    && chamado.ResponsavelId == null
                    && chamado.Situacao != SituacaoChamado.Fechado)
                .ExecuteUpdateAsync(
                    atualizacoes => atualizacoes.SetProperty(
                        chamado => chamado.ResponsavelId,
                        usuarioId),
                    HttpContext.RequestAborted);

            if (quantidade > 0)
            {
                _context.HistoricosChamados.Add(new HistoricoChamado
                {
                    ChamadoId = id,
                    AutorId = usuarioId,
                    AutorNome = autorNome,
                    Tipo = TipoEventoChamado.Atribuicao,
                    DataRegistro = DateTimeOffset.UtcNow
                });

                await _context.SaveChangesAsync(HttpContext.RequestAborted);
                await transacao.CommitAsync(HttpContext.RequestAborted);

                return NoContent();
            }

            var atual = await ChamadosVisiveis()
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.ResponsavelId,
                    chamado.Situacao
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (atual is null)
            {
                return NotFound();
            }

            if (atual.Situacao == SituacaoChamado.Fechado)
            {
                return Conflict(new
                {
                    mensagem = "Chamados fechados não podem ser assumidos."
                });
            }

            if (atual.ResponsavelId == usuarioId)
            {
                return NoContent();
            }

            return Conflict(new
            {
                mensagem =
                    "Este chamado já foi assumido por outra pessoa. As informações serão atualizadas."
            });
        }

        [HttpPut("{id:int}/classificacao")]
        [Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Classificar(
            int id,
            [FromBody] ClassificarChamadoRequest dados,
            [FromQuery] bool meus = false)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
                return Unauthorized();

            if (meus && User.IsInRole(PerfisAcesso.Principal))
                return Forbid();

            if (dados.Impacto is not ImpactoChamado impacto ||
                !Enum.IsDefined(impacto) ||
                dados.Urgencia is not UrgenciaChamado urgencia ||
                !Enum.IsDefined(urgencia))
            {
                return BadRequest(new { mensagem = "Selecione um impacto e uma urgência válidos." });
            }

            var cancelamento = HttpContext.RequestAborted;

            string? categoriaNome = null;
            if (dados.CategoriaId is int categoriaId)
            {
                categoriaNome = await _context.CategoriasChamados
                    .Where(categoria => categoria.Id == categoriaId)
                    .Select(categoria => categoria.Nome)
                    .SingleOrDefaultAsync(cancelamento);

                if (categoriaNome is null)
                    return BadRequest(new { mensagem = "A categoria selecionada não existe." });
            }

            var prioridade = ((int)impacto + (int)urgencia) switch
            {
                <= 3 => PrioridadeChamado.Baixa,
                4 => PrioridadeChamado.Média,
                5 => PrioridadeChamado.Alta,
                _ => PrioridadeChamado.Critica
            };

            var consulta = ChamadosVisiveis(meus)
                .Where(chamado => chamado.Id == id);

            var atual = await consulta
                .Select(chamado => new
                {
                    chamado.ResponsavelId,
                    chamado.Situacao,
                    chamado.CategoriaId,
                    CategoriaNome = chamado.Categoria == null ? null : chamado.Categoria.Nome,
                    chamado.Impacto,
                    chamado.Urgencia,
                    chamado.Prioridade
                })
                .SingleOrDefaultAsync(cancelamento);

            if (atual is null)
                return NotFound();

            if (atual.ResponsavelId != usuarioId)
                return Forbid();

            if (atual.Situacao == SituacaoChamado.Fechado)
                return Conflict(new { mensagem = "Chamados fechados não podem ser classificados." });

            if (atual.CategoriaId == dados.CategoriaId
                && atual.Impacto == impacto
                && atual.Urgencia == urgencia
                && atual.Prioridade == prioridade)
            {
                return NoContent();
            }

            var autorNome = await ObterNomeAutorHistoricoAsync(usuarioId);
            if (autorNome is null)
                return Unauthorized();

            await using var transacao = await _context.Database.BeginTransactionAsync(cancelamento);

            var alterados = await consulta
                .Where(chamado => chamado.ResponsavelId == usuarioId
                    && chamado.Situacao != SituacaoChamado.Fechado
                    && chamado.CategoriaId == atual.CategoriaId
                    && chamado.Impacto == atual.Impacto
                    && chamado.Urgencia == atual.Urgencia
                    && chamado.Prioridade == atual.Prioridade)
                .ExecuteUpdateAsync(atualizacao => atualizacao
                    .SetProperty(chamado => chamado.CategoriaId, dados.CategoriaId)
                    .SetProperty(chamado => chamado.Impacto, (ImpactoChamado?)impacto)
                    .SetProperty(chamado => chamado.Urgencia, (UrgenciaChamado?)urgencia)
                    .SetProperty(chamado => chamado.Prioridade, (PrioridadeChamado?)prioridade),
                    cancelamento);

            if (alterados == 0)
            {
                return Conflict(new
                {
                    mensagem = "O chamado mudou durante a alteração. Atualize a página antes de tentar novamente."
                });
            }

            _context.HistoricosChamados.Add(new HistoricoChamado
            {
                ChamadoId = id,
                AutorId = usuarioId,
                AutorNome = autorNome,
                Tipo = TipoEventoChamado.AlteracaoClassificacao,
                DadosClassificacao = JsonSerializer.SerializeToElement(new
                {
                    anterior = new
                    {
                        categoriaId = atual.CategoriaId,
                        categoriaNome = atual.CategoriaNome,
                        impacto = atual.Impacto,
                        urgencia = atual.Urgencia,
                        prioridade = atual.Prioridade
                    },
                    nova = new
                    {
                        categoriaId = dados.CategoriaId,
                        categoriaNome,
                        impacto,
                        urgencia,
                        prioridade
                    }
                }),
                DataRegistro = DateTimeOffset.UtcNow
            });

            await _context.SaveChangesAsync(cancelamento);
            await transacao.CommitAsync(cancelamento);

            return NoContent();
        }

        [HttpPatch("{id:int}/situacao")]
        [Authorize(Roles =
            PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlterarSituacao(
            int id,
            [FromBody] AlterarSituacaoChamadoRequest dados)
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized();
            }

            var atual = await ChamadosVisiveis()
                .Where(chamado => chamado.Id == id)
                .Select(chamado => new
                {
                    chamado.ResponsavelId,
                    chamado.Situacao,
                    chamado.DataResolucao,
                    chamado.Prioridade
                })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (atual is null)
            {
                return NotFound();
            }

            if (atual.ResponsavelId != usuarioId)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    mensagem =
                        "Somente o responsável pode alterar a situação deste chamado."
                });
            }

            if (atual.Situacao != dados.SituacaoAtual)
            {
                return Conflict(new
                {
                    mensagem =
                        "A situação mudou desde a consulta. As informações serão atualizadas."
                });
            }

            if (atual.Situacao == dados.NovaSituacao)
            {
                return NoContent();
            }

            if (atual.Situacao == SituacaoChamado.Fechado)
            {
                return Conflict(new
                {
                    mensagem =
                        "O chamado está fechado e não pode ser reaberto."
                });
            }

            if (dados.NovaSituacao == SituacaoChamado.Fechado
                && atual.Situacao != SituacaoChamado.Resolvido)
            {
                return Conflict(new
                {
                    mensagem = "Resolva o chamado antes de fechá-lo."
                });
            }

            var exigePrioridade = dados.NovaSituacao is SituacaoChamado.Resolvido or SituacaoChamado.Fechado;

            if (exigePrioridade && atual.Prioridade is null)
            {
                return Conflict(new
                {
                    mensagem = "Classifique a prioridade antes de resolver ou fechar o chamado."
                });
            }

            var autorNome = await ObterNomeAutorHistoricoAsync(usuarioId);

            if(autorNome is null)
            {
                return Unauthorized();
            }

            var instante = DateTimeOffset.UtcNow;

            DateTimeOffset? dataResolucao =
                dados.NovaSituacao == SituacaoChamado.Resolvido
                    ? instante
                    : null;

            await using var transacao = await _context.Database
                .BeginTransactionAsync(HttpContext.RequestAborted);

            var quantidade = await ChamadosVisiveis()
                .Where(chamado =>
                    chamado.Id == id
                    && chamado.ResponsavelId == usuarioId
                    && chamado.Situacao == dados.SituacaoAtual
                    && chamado.Situacao != SituacaoChamado.Fechado
                    && (!exigePrioridade || chamado.Prioridade != null))
                .ExecuteUpdateAsync(
                    atualizacoes => atualizacoes
                        .SetProperty(
                            chamado => chamado.Situacao,
                            dados.NovaSituacao)
                        .SetProperty(
                            chamado => chamado.DataResolucao,
                            chamado => dados.NovaSituacao == SituacaoChamado.Fechado
                                ? chamado.DataResolucao
                                : dataResolucao),
                    HttpContext.RequestAborted);

            if (quantidade == 0)
            {
                return Conflict(new
                {
                    mensagem =
                        "O chamado mudou durante a alteração. As informações serão atualizadas."
                });
            }

            _context.HistoricosChamados.Add(new HistoricoChamado
            {
                ChamadoId = id,
                AutorId = usuarioId,
                AutorNome = autorNome,
                Tipo = TipoEventoChamado.AlteracaoSituacao,
                SituacaoAnterior = atual.Situacao,
                NovaSituacao = dados.NovaSituacao,
                DataRegistro = instante
            });

            await _context.SaveChangesAsync(HttpContext.RequestAborted);
            await transacao.CommitAsync(HttpContext.RequestAborted);

            return NoContent();
        }

        [HttpGet("{id:int}/historico")]
        public async Task<IActionResult> ListarHistorico(
            int id,
            [FromQuery] bool meus = false)
        {
            if (meus && User.IsInRole(PerfisAcesso.Principal))
            {
                return Forbid();
            }

            var visivel = await ChamadosVisiveis(meus)
                .AnyAsync(
                    chamado => chamado.Id == id,
                    HttpContext.RequestAborted);

            if(!visivel)
            {
                return NotFound();
            }

            var eventos = await _context.HistoricosChamados.AsNoTracking()
                .Where(evento => evento.ChamadoId == id)
                .OrderBy(evento => evento.DataRegistro)
                .ThenBy(evento => evento.Id)
                .Select(evento => new
                {
                    evento.Id,
                    evento.Tipo,
                    evento.AutorNome,
                    evento.DataRegistro,
                    evento.SituacaoAnterior,
                    evento.NovaSituacao,
                    evento.DadosClassificacao
                })
                .ToListAsync(HttpContext.RequestAborted);

            return Ok(eventos);
        }

        [HttpPost]
        [Authorize(Policy = PoliticasAcesso.CriarChamados)]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Criar(
            [FromBody] CriarChamadoRequest dados)
        {
            return CriarChamadoAsync(dados);
        }

        [HttpPost("com-anexos")]
        [Consumes("multipart/form-data")]
        [Authorize(Policy = PoliticasAcesso.CriarChamados)]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(33 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 33 * 1024 * 1024)]
        public async Task<IActionResult> CriarComAnexos(
            [FromForm] CriarChamadoComAnexosRequest dados)
        {
            List<AnexoPreparado> anexos;

            try
            {
                anexos = await ValidadorAnexos.PrepararAsync(
                    dados.Arquivos, HttpContext.RequestAborted);
            }
            catch (InvalidDataException falha)
            {
                return BadRequest(new { mensagem = falha.Message });
            }

            return await CriarChamadoAsync(dados, anexos);
        }

        private async Task<IActionResult> CriarChamadoAsync(
            CriarChamadoRequest dados,
            IReadOnlyList<AnexoPreparado>? anexos = null)
        {

            var solicitanteId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(solicitanteId))
            {
                return Unauthorized();
            }

            try
            {
                var chamado = await _criacao.CriarAsync(
                    solicitanteId,
                    dados.Titulo,
                    dados.Descricao,
                    dados.CategoriaId,
                    HttpContext.RequestAborted,
                    anexos);

                if (chamado is null)
                    return BadRequest(new { mensagem = "A categoria selecionada não existe." });

                var exibirProtocoloGeral = ExibirProtocoloGeral();

                return StatusCode(StatusCodes.Status201Created, new
                {
                    chamado.Id,
                    chamado.NumeroPessoal,

                    NumeroExibicao = exibirProtocoloGeral
                        ? chamado.Id
                        : chamado.NumeroPessoal,

                    chamado.Titulo,
                    chamado.Descricao,
                    chamado.CategoriaId,
                    chamado.Situacao,
                    chamado.DataAbertura
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    mensagem =
                        "Não foi possível concluir a numeração devido a acessos simultâneos. Tente novamente."
                });
            }
        }
    }
}
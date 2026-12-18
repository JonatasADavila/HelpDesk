using System.ComponentModel.DataAnnotations;
using HelpDask.Data;
using HelpDask.Models;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Controllers;

[ApiController]
[Route("api/contas/{id}/perifericos")]
[Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
public class PerifericosContaController(HelpDaskContext contexto) : ControllerBase
{
    private static readonly string[] Tipos =
        ["Notebook", "PC", "Mouse", "Headset", "Adaptador de rede", "Adaptador USB-C", "Outro"];

    public sealed record Dados(
        [Required, MaxLength(40)] string Tipo,
        [MaxLength(160)] string? Descricao,
        DetalhesPeriferico? Detalhes = null);

    [HttpGet]
    public async Task<IActionResult> Listar(string id, CancellationToken cancelamento)
    {
        if (!await contexto.Users.AnyAsync(conta => conta.Id == id, cancelamento)) return NotFound();

        var equipamentos = await contexto.PerifericosContas.AsNoTracking()
            .Where(item => item.ContaId == id)
            .OrderBy(item => item.Tipo).ThenBy(item => item.Id)
            .Select(item => new { item.Id, item.Tipo, item.Descricao, item.Detalhes })
            .ToListAsync(cancelamento);

        return Ok(new { Equipamentos = equipamentos, Tipos });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adicionar(string id, Dados dados, CancellationToken cancelamento)
    {
        if (!Validar(dados)) return BadRequest(new { mensagem = "Selecione um tipo válido. Para Outro, informe o modelo ou uma observação." });
        if (!await contexto.Users.AnyAsync(conta => conta.Id == id, cancelamento)) return NotFound();

        var equipamento = new PerifericoConta { ContaId = id };
        Aplicar(equipamento, dados);

        contexto.PerifericosContas.Add(equipamento);
        await contexto.SaveChangesAsync(cancelamento);
        return Ok(new { equipamento.Id, equipamento.Tipo, equipamento.Descricao, equipamento.Detalhes });
    }

    [HttpPut("{equipamentoId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        string id, int equipamentoId, Dados dados, CancellationToken cancelamento)
    {
        if (!Validar(dados)) return BadRequest(new { mensagem = "Selecione um tipo válido. Para Outro, informe o modelo ou uma observação." });

        var equipamento = await contexto.PerifericosContas
            .SingleOrDefaultAsync(item => item.ContaId == id && item.Id == equipamentoId, cancelamento);

        if (equipamento is null) return NotFound();

        Aplicar(equipamento, dados);
        await contexto.SaveChangesAsync(cancelamento);
        return NoContent();
    }

    [HttpDelete("{equipamentoId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remover(
    string id, int equipamentoId, CancellationToken cancelamento)
    {
        var removidos = await contexto.PerifericosContas
            .Where(item => item.ContaId == id && item.Id == equipamentoId)
            .ExecuteDeleteAsync(cancelamento);

        return removidos == 0 ? NotFound() : NoContent();
    }

    private static bool Validar(Dados dados) =>
        Tipos.Contains(dados.Tipo) && (dados.Tipo != "Outro" ||
            !string.IsNullOrWhiteSpace(dados.Descricao) ||
            !string.IsNullOrWhiteSpace(dados.Detalhes?.Modelo));

    private static void Aplicar(PerifericoConta equipamento, Dados dados)
    {
        var detalhes = dados.Detalhes ?? equipamento.Detalhes;
        equipamento.Tipo = dados.Tipo;
        equipamento.Descricao = dados.Descricao?.Trim() ?? string.Empty;

        var destino = equipamento.Detalhes;
        destino.Modelo = Limpar(detalhes.Modelo);
        destino.Identificacao = Limpar(detalhes.Identificacao);

        var computador = dados.Tipo is "PC" or "Notebook";
        destino.NomeComputador = computador ? Limpar(detalhes.NomeComputador) : null;
        destino.LoginComputador = computador ? Limpar(detalhes.LoginComputador) : null;
        destino.Processador = computador ? Limpar(detalhes.Processador) : null;
        destino.Memoria = computador ? Limpar(detalhes.Memoria) : null;
        destino.Armazenamento = computador ? Limpar(detalhes.Armazenamento) : null;
        destino.EnderecoMac = computador ? Limpar(detalhes.EnderecoMac) : null;
        destino.ProdutoId = computador ? Limpar(detalhes.ProdutoId) : null;
    }

    private static string? Limpar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

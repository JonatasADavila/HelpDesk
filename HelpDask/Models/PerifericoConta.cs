using System.ComponentModel.DataAnnotations;

namespace HelpDask.Models;

public class PerifericoConta
{
    public int Id { get; set; }
    public string ContaId { get; set; } = string.Empty;
    public Usuario Conta { get; set; } = null!;

    [MaxLength(40)]
    public string Tipo { get; set; } = string.Empty;

    [MaxLength(160)]
    public string Descricao { get; set; } = string.Empty;

    public DetalhesPeriferico Detalhes { get; set; } = new();
}


public class DetalhesPeriferico
{
    [MaxLength(120)]
    public string? Modelo { get; set; }

    [MaxLength(80)]
    public string? Identificacao { get; set; }

    [MaxLength(80)]
    public string? NomeComputador { get; set; }

    [MaxLength(80)]
    public string? LoginComputador { get; set; }

    [MaxLength(120)]
    public string? Processador { get; set; }

    [MaxLength(80)]
    public string? Memoria { get; set; }

    [MaxLength(120)]
    public string? Armazenamento { get; set; }

    [MaxLength(40)]
    public string? EnderecoMac { get; set; }

    [MaxLength(80)]
    public string? ProdutoId { get; set; }
}

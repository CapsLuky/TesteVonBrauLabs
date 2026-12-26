namespace Core.DeviceIot.Models;

/// <summary>
/// Representa um parâmetro de um comando de dispositivo IoT.
/// </summary>
public record Parameter
{
    /// <summary>
    /// Nome do parâmetro.
    /// </summary>
    public string? Type { get; init; }
    public List<string>? Options { get; init; }
    public int? Minimum { get; init; }
    public int? Maximum { get; init; }
    public bool Required { get; init; } = true;
    public string Name { get; init; } = string.Empty;
    
    /// <summary>
    /// Descrição do parâmetro, incluindo detalhes de sua utilização, valores possíveis e funcionamento esperado da operação de acordo com esses valores.
    /// </summary>
    public string Description { get; init; } = string.Empty;
}

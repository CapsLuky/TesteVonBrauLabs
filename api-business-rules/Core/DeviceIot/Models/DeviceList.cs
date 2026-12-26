namespace Core.DeviceIot.Models;

/// <summary>
/// Representa uma lista de identificadores de dispositivos IoT.
/// </summary>
public record DeviceList
{
    /// <summary>
    /// Lista de identificadores únicos dos dispositivos cadastrados na plataforma.
    /// </summary>
    public List<Device>? Summaries { get; init; }
    public List<string> Identifiers { get; init; } = [];
}

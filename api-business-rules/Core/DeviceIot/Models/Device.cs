namespace Core.DeviceIot.Models;

/// <summary>
/// Representa um dispositivo IoT cadastrado na plataforma.
/// </summary>
public record Device
{
    /// <summary>
    /// Identificador único do dispositivo.
    /// </summary>
    public bool? Available { get; init; }
    public bool? Simulated { get; init; }
    public string? Location { get; init; }
    public string? Category { get; init; }
    public string Identifier { get; init; } = string.Empty;
    
    /// <summary>
    /// Descrição do dispositivo, incluindo detalhes do seu uso e das informações geradas.
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Nome do fabricante do dispositivo.
    /// </summary>
    public string Manufacturer { get; set; } = string.Empty;
    
    /// <summary>
    /// URL de acesso ao dispositivo.
    /// </summary>
    public string Url { get; set; } = string.Empty;
    
    /// <summary>
    /// Lista de comandos disponibilizados pelo dispositivo.
    /// </summary>
    public List<CommandDescription> Commands { get; set; } = new();
}
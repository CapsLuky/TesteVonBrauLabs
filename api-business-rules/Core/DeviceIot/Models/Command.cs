namespace Core.DeviceIot.Models;

/// <summary>
/// Representa um comando que pode ser executado em um dispositivo IoT.
/// </summary>
public record Command
{
    /// <summary>
    /// Sequência de bytes enviados para execução do comando.
    /// </summary>
    public string CommandString { get; init; } = string.Empty;
    
    /// <summary>
    /// Lista de parâmetros aceitos pelo comando.
    /// </summary>
    public List<Parameter> Parameters { get; init; } = new();
}

namespace Core.DeviceIot.Models;

/// <summary>
/// Descreve detalhadamente um comando disponível em um dispositivo IoT.
/// </summary>
public record CommandDescription
{
    /// <summary>
    /// Nome da operação executada pelo dispositivo.
    /// </summary>
    public string Operation { get; init; } = string.Empty;
    
    /// <summary>
    /// Descrição e detalhes adicionais sobre a operação e/ou o comando.
    /// </summary>
    public string Description { get; init; } = string.Empty;
    
    /// <summary>
    /// Comando a ser executado com seus parâmetros.
    /// </summary>
    public Command Command { get; init; } = new();
    
    /// <summary>
    /// Descrição do resultado esperado da execução do comando.
    /// </summary>
    public string Result { get; init; } = string.Empty;
    
    /// <summary>
    /// Definição do formato dos dados retornados pelo comando, usando o padrão OpenAPI para especificação de schemas.
    /// </summary>
    public string Format { get; init; } = string.Empty;
}

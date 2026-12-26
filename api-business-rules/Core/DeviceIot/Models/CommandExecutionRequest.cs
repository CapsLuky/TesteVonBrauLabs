namespace Core.DeviceIot.Models;

/// <summary>
/// Representa uma requisição de execução de comando para o Python Agent.
/// Esta classe encapsula os dados necessários para executar um comando em um dispositivo IoT.
/// </summary>
[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public record CommandExecutionRequest
{
    /// <summary>
    /// Identificador único do dispositivo onde o comando será executado.
    /// </summary>
    public string DeviceId { get; init; } = string.Empty;

    /// <summary>
    /// Nome do comando a ser executado no dispositivo.
    /// Deve corresponder a um comando disponível no schema do dispositivo.
    /// </summary>
    public string Command { get; init; } = string.Empty;

    /// <summary>
    /// Dicionário de parâmetros do comando.
    /// Chave: nome do parâmetro conforme definido no schema do dispositivo.
    /// Valor: valor do parâmetro a ser enviado ao dispositivo.
    /// </summary>
    public Dictionary<string, string> Parameters { get; init; } = new();
}

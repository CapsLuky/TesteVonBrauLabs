namespace Core.DeviceIot.Models;

/// <summary>
/// Representa o resultado da execução de um comando em um dispositivo IoT.
/// Retornado pelo Python Agent após a comunicação Telnet/TCP com o dispositivo físico.
/// </summary>
public record CommandExecutionResult
{
    /// <summary>
    /// Indica se o comando foi executado com sucesso no dispositivo.
    /// True: comando executado e resposta recebida com sucesso.
    /// False: falha na execução (timeout, erro de conexão, erro do dispositivo, etc.).
    /// </summary>
    public System.Text.Json.JsonElement? Data { get; init; }
    public int? ExecutionTimeMs { get; init; }
    public bool Success { get; init; }

    /// <summary>
    /// Resposta retornada pelo dispositivo após a execução do comando.
    /// Contém os dados brutos recebidos via Telnet/TCP.
    /// Vazio se Success = false.
    /// </summary>
    public string Response { get; init; } = string.Empty;

    /// <summary>
    /// Mensagem de erro detalhada em caso de falha na execução.
    /// Null ou vazio se Success = true.
    /// Exemplos: "Connection timeout", "Device not responding", "Invalid command format".
    /// </summary>
    public string? Error { get; init; }
}

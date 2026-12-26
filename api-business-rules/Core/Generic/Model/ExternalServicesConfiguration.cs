namespace Core.Generic.Model;

/// <summary>
/// Configuração dos serviços externos utilizados pela API.
/// </summary>
public record ExternalServicesConfiguration
{
    public CIoTDApiConfiguration CIoTDApi { get; init; } = new();
    /// <summary>
    /// Configuração do Python Agent para comunicação com dispositivos IoT.
    /// O Python Agent fornece mock dos dados CIoTD e executa comandos via Telnet/TCP.
    /// </summary>
    public PythonAgentConfiguration PythonAgent { get; init; } = new();
}

/// <summary>
/// Configuração do Python Agent (FastAPI).
/// </summary>
public record PythonAgentConfiguration
{
    /// <summary>
    /// URL base do Python Agent.
    /// </summary>
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>
    /// Timeout em segundos para requisições ao Python Agent.
    /// Valor padrão: 60 segundos (maior devido à comunicação Telnet).
    /// </summary>
    public int Timeout { get; init; } = 60;
}

/// <summary>
/// Configuração de políticas de resiliência para clientes HTTP.
/// </summary>
public record HttpClientConfiguration
{
    /// <summary>
    /// Número de tentativas de retry em caso de falhas transitórias.
    /// Valor padrão: 3 tentativas.
    /// </summary>
    public int RetryCount { get; init; } = 3;

    /// <summary>
    /// Delay base em segundos para retry com backoff exponencial.
    /// Valor padrão: 2 segundos.
    /// </summary>
    public int RetryDelaySeconds { get; init; } = 2;
}

// Configuration retained for the standalone CIoTD adapter.
public record CIoTDApiConfiguration
{
    public string BaseUrl { get; init; } = string.Empty;
    public int Timeout { get; init; } = 30;
}

namespace Core.Common;

/// <summary>
/// Códigos de erro padronizados para a API de Gerenciamento de Dispositivos IoT.
/// </summary>
public static class ErrorCodes
{
    // Erros de validação
    
    /// <summary>
    /// Erro genérico de validação de dados.
    /// </summary>
    public const string ValidationError = "VALIDATION_ERROR";
    
    /// <summary>
    /// Parâmetros obrigatórios ausentes na requisição.
    /// </summary>
    public const string MissingParameters = "MISSING_PARAMETERS";
    
    /// <summary>
    /// Parâmetro fornecido é inválido.
    /// </summary>
    public const string InvalidParameter = "INVALID_PARAMETER";

    // Erros de recurso
    
    /// <summary>
    /// Dispositivo não encontrado no sistema.
    /// </summary>
    public const string DeviceNotFound = "DEVICE_NOT_FOUND";
    
    /// <summary>
    /// Comando não encontrado no schema do dispositivo.
    /// </summary>
    public const string CommandNotFound = "COMMAND_NOT_FOUND";
    
    /// <summary>
    /// Dispositivo com o identificador fornecido já existe.
    /// </summary>
    public const string DeviceAlreadyExists = "DEVICE_ALREADY_EXISTS";

    // Erros de comunicação
    
    /// <summary>
    /// Erro de rede ao comunicar com serviço externo.
    /// </summary>
    public const string NetworkError = "NETWORK_ERROR";
    
    /// <summary>
    /// Timeout ao comunicar com serviço externo.
    /// </summary>
    public const string Timeout = "TIMEOUT";
    
    /// <summary>
    /// Erro retornado pela API CIoTD.
    /// </summary>
    public const string ApiError = "API_ERROR";
    
    /// <summary>
    /// Erro retornado pelo Python Agent.
    /// </summary>
    public const string AgentError = "AGENT_ERROR";

    // Erros de autorização
    
    /// <summary>
    /// Usuário não autenticado.
    /// </summary>
    public const string Unauthorized = "UNAUTHORIZED";
    
    /// <summary>
    /// Usuário não tem permissão para acessar o recurso.
    /// </summary>
    public const string Forbidden = "FORBIDDEN";

    // Erros internos
    
    /// <summary>
    /// Erro interno do servidor.
    /// </summary>
    public const string InternalError = "INTERNAL_ERROR";
    
    /// <summary>
    /// Erro inesperado não categorizado.
    /// </summary>
    public const string UnexpectedError = "UNEXPECTED_ERROR";
    
    /// <summary>
    /// Operação não suportada.
    /// </summary>
    public const string NotSupported = "NOT_SUPPORTED";
}

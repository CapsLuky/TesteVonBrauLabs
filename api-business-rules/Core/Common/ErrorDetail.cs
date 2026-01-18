namespace Core.Common;

/// <summary>
/// Representa um detalhe de erro ocorrido durante o processamento de uma operação.
/// </summary>
public record ErrorDetail
{
    /// <summary>
    /// Código identificador do erro.
    /// </summary>
    public string Code { get; init; }
    
    /// <summary>
    /// Mensagem descritiva do erro.
    /// </summary>
    public string Message { get; init; }
    
    /// <summary>
    /// Metadados adicionais sobre o erro (opcional).
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }

    /// <summary>
    /// Inicializa uma nova instância de ErrorDetail.
    /// </summary>
    /// <param name="code">Código identificador do erro.</param>
    /// <param name="message">Mensagem descritiva do erro.</param>
    /// <param name="metadata">Metadados adicionais sobre o erro (opcional).</param>
    public ErrorDetail(string code, string message, Dictionary<string, string>? metadata = null)
    {
        Code = code;
        Message = message;
        Metadata = metadata;
    }
}
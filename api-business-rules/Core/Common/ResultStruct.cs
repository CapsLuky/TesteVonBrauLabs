namespace Core.Common;

/// <summary>
/// Estrutura que representa o resultado de uma operação, podendo conter um valor de sucesso ou uma lista de erros.
/// </summary>
/// <typeparam name="T">Tipo do valor retornado em caso de sucesso.</typeparam>
public readonly struct Result<T>
{
    /// <summary>
    /// Valor retornado em caso de sucesso da operação.
    /// </summary>
    public T? Value { get; }
    
    /// <summary>
    /// Indica se a operação foi executada com sucesso.
    /// </summary>
    public bool IsSuccess { get; }
    
    /// <summary>
    /// Lista de erros ocorridos durante a operação, caso tenha falhado.
    /// </summary>
    public IReadOnlyList<ErrorDetail> Errors { get; }

    [System.Text.Json.Serialization.JsonConstructor]
    public Result(T? value, bool isSuccess, IReadOnlyList<ErrorDetail> errors)
    {
        Value = value;
        IsSuccess = isSuccess;
        Errors = errors;
    }

    /// <summary>
    /// Cria um resultado de sucesso com o valor especificado.
    /// </summary>
    /// <param name="value">Valor a ser retornado.</param>
    /// <returns>Resultado de sucesso contendo o valor.</returns>
    public static Result<T> Ok(T value)
        => new(value, true, Array.Empty<ErrorDetail>());

    /// <summary>
    /// Cria um resultado de falha com a lista de erros especificada.
    /// </summary>
    /// <param name="errors">Lista de erros ocorridos.</param>
    /// <returns>Resultado de falha contendo os erros.</returns>
    public static Result<T> Fail(IReadOnlyList<ErrorDetail> errors)
        => new(default, false, errors);

    /// <summary>
    /// Conversão implícita de um valor para Result, tratado como sucesso.
    /// </summary>
    /// <param name="value">Valor a ser convertido.</param>
    public static implicit operator Result<T>(T value)
        => Ok(value);
}
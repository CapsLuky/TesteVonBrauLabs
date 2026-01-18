using Core.Common;
using Core.DeviceIot.Models;

namespace Core.DeviceIot.Abstractions;

/// <summary>
/// Interface para cliente HTTP que se comunica com o Python Agent (FastAPI).
/// O Python Agent é responsável por:
/// 1. Fornecer mock dos dados do CIoTD (lista de dispositivos, detalhes, comandos)
/// 2. Executar comandos em dispositivos IoT físicos via proxy Telnet/TCP
/// </summary>
public interface IPythonAgentClient
{
    /// <summary>
    /// Obtém a lista de todos os dispositivos cadastrados (mock interno do Python Agent).
    /// </summary>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo DeviceList com identificadores dos dispositivos em caso de sucesso,
    /// ou lista de erros em caso de falha (NetworkError, Timeout, AgentError).
    /// </returns>
    Task<Result<DeviceList>> GetDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém os detalhes completos de um dispositivo específico (mock interno do Python Agent).
    /// Inclui informações do fabricante, descrição e lista de comandos disponíveis.
    /// </summary>
    /// <param name="id">Identificador único do dispositivo.</param>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo Device com todos os detalhes (incluindo comandos disponíveis) em caso de sucesso,
    /// ou lista de erros em caso de falha (DeviceNotFound, NetworkError, Timeout, AgentError).
    /// </returns>
    Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executa um comando em um dispositivo IoT através do Python Agent.
    /// O Python Agent atua como proxy, conectando-se ao dispositivo via Telnet/TCP,
    /// enviando o comando formatado (comando + parâmetros + \r) e retornando a resposta do dispositivo.
    /// </summary>
    /// <param name="deviceId">Identificador único do dispositivo onde o comando será executado.</param>
    /// <param name="commandName">Nome do comando a ser executado (deve existir no schema do dispositivo).</param>
    /// <param name="parameters">Dicionário de parâmetros do comando (chave: nome do parâmetro, valor: valor do parâmetro).</param>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo CommandExecutionResult com o resultado da execução em caso de sucesso,
    /// ou lista de erros em caso de falha (NetworkError, Timeout, AgentError, CommandExecutionError).
    /// </returns>
    Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId,
        string commandName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default);
}

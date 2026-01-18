using Core.Common;
using Core.DeviceIot.Models;

namespace Core.DeviceIot.Services;

/// <summary>
/// Interface para serviço de gerenciamento de dispositivos IoT
/// </summary>
public interface IDeviceService
{
    /// <summary>
    /// Retorna todos os identificadores de dispositivos cadastrados
    /// </summary>
    Task<Result<DeviceList>> GetAllDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca um dispositivo pelo identificador
    /// </summary>
    Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cadastra um novo dispositivo
    /// </summary>
    Task<Result<Device>> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza os dados de um dispositivo existente
    /// </summary>
    /// <param name="id">Identificador do dispositivo</param>
    /// <param name="device">Dados atualizados do dispositivo</param>
    /// <param name="userId">Identificador do usuário solicitante</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dispositivo atualizado ou null se não encontrado</returns>
    Task<Result<Device?>> UpdateDeviceAsync(string id, Device device, string? userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove um dispositivo
    /// </summary>
    /// <param name="id">Identificador do dispositivo</param>
    /// <param name="userId">Identificador do usuário solicitante</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dispositivo removido ou null se não encontrado</returns>
    Task<Result<Device?>> DeleteDeviceAsync(string id, string? userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executa um comando em um dispositivo IoT
    /// </summary>
    /// <param name="deviceId">Identificador do dispositivo</param>
    /// <param name="commandName">Nome do comando a ser executado</param>
    /// <param name="parameters">Parâmetros do comando</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Resultado da execução do comando</returns>
    Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId,
        string commandName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default);
}

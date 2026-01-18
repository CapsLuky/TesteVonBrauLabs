using Core.Common;
using Core.DeviceIot.Models;

namespace Core.DeviceIot.Abstractions;

/// <summary>
/// Interface para cliente HTTP que se comunica com a API CIoTD (Community IoT Device).
/// Responsável por gerenciar operações CRUD de dispositivos IoT na plataforma externa.
/// </summary>
public interface ICIoTDApiClient
{
    /// <summary>
    /// Obtém a lista de todos os dispositivos cadastrados na plataforma CIoTD.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo DeviceList com identificadores dos dispositivos em caso de sucesso,
    /// ou lista de erros em caso de falha (NetworkError, Timeout, ApiError).
    /// </returns>
    Task<Result<DeviceList>> GetDevicesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém os detalhes completos de um dispositivo específico pelo seu identificador.
    /// </summary>
    /// <param name="id">Identificador único do dispositivo.</param>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo Device com todos os detalhes (incluindo comandos disponíveis) em caso de sucesso,
    /// ou lista de erros em caso de falha (DeviceNotFound, NetworkError, Timeout, ApiError).
    /// </returns>
    Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cria um novo dispositivo na plataforma CIoTD.
    /// </summary>
    /// <param name="device">Dados do dispositivo a ser criado.</param>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo Device criado com identificador atribuído em caso de sucesso,
    /// ou lista de erros em caso de falha (ValidationError, NetworkError, Timeout, ApiError).
    /// </returns>
    Task<Result<Device>> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza os dados de um dispositivo existente na plataforma CIoTD.
    /// </summary>
    /// <param name="id">Identificador único do dispositivo a ser atualizado.</param>
    /// <param name="device">Novos dados do dispositivo.</param>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo Device atualizado em caso de sucesso,
    /// ou lista de erros em caso de falha (DeviceNotFound, ValidationError, NetworkError, Timeout, ApiError).
    /// </returns>
    Task<Result<Device>> UpdateDeviceAsync(string id, Device device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove um dispositivo da plataforma CIoTD.
    /// </summary>
    /// <param name="id">Identificador único do dispositivo a ser removido.</param>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo Device removido em caso de sucesso,
    /// ou lista de erros em caso de falha (DeviceNotFound, NetworkError, Timeout, ApiError).
    /// </returns>
    Task<Result<Device>> DeleteDeviceAsync(string id, CancellationToken cancellationToken = default);
}

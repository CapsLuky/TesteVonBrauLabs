using System.Net.Http.Json;
using Core.Common;
using Core.DeviceIot.Abstractions;
using Core.DeviceIot.Models;
using Microsoft.Extensions.Logging;

namespace Infrastruture.DeviceIot.Integrations;

/// <summary>
/// Cliente HTTP para comunicação com o Python Agent (FastAPI).
/// O Python Agent é responsável por:
/// 1. Fornecer mock dos dados do CIoTD (lista de dispositivos, detalhes, comandos)
/// 2. Executar comandos em dispositivos IoT físicos via proxy Telnet/TCP
/// </summary>
public class PythonAgentClient : IPythonAgentClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PythonAgentClient> _logger;

    /// <summary>
    /// Inicializa uma nova instância do cliente Python Agent.
    /// </summary>
    /// <param name="httpClient">Cliente HTTP configurado com a URL base do Python Agent.</param>
    /// <param name="logger">Logger para registro de operações e erros.</param>
    public PythonAgentClient(HttpClient httpClient, ILogger<PythonAgentClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Obtém a lista de todos os dispositivos cadastrados (mock interno do Python Agent).
    /// </summary>
    /// <param name="cancellationToken">Token de cancelamento para a operação assíncrona.</param>
    /// <returns>
    /// Result contendo DeviceList com identificadores dos dispositivos em caso de sucesso,
    /// ou lista de erros em caso de falha (NetworkError, Timeout, AgentError).
    /// </returns>
    public async Task<Result<DeviceList>> GetDevicesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando lista de dispositivos do Python Agent");

            var response = await _httpClient.GetAsync("/devices", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Python Agent retornou erro {StatusCode}: {Content}", response.StatusCode, errorContent);

                return Result<DeviceList>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, $"Erro ao buscar dispositivos: {response.ReasonPhrase}")
                });
            }

            var deviceList = await response.Content.ReadFromJsonAsync<DeviceList>(cancellationToken);

            if (deviceList == null)
            {
                _logger.LogError("Python Agent retornou resposta nula para lista de dispositivos");
                return Result<DeviceList>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, "Resposta inválida do Python Agent")
                });
            }

            _logger.LogInformation("Lista de dispositivos obtida com sucesso. Total: {Count}", deviceList.Identifiers?.Count ?? 0);
            return Result<DeviceList>.Ok(deviceList);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao comunicar com Python Agent");
            return Result<DeviceList>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com o Python Agent")
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<DeviceList>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com o Python Agent")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao buscar dispositivos via Python Agent");
            return Result<DeviceList>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.UnexpectedError, $"Erro inesperado: {ex.Message}")
            });
        }
    }

    public async Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando dispositivo {DeviceId} do Python Agent", id);

            var response = await _httpClient.GetAsync($"/devices/{id}", cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Dispositivo {DeviceId} não encontrado", id);
                return Result<Device>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {id} não encontrado")
                });
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Python Agent retornou erro {StatusCode}: {Content}", response.StatusCode, errorContent);

                return Result<Device>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, $"Erro ao buscar dispositivo: {response.ReasonPhrase}")
                });
            }

            var device = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);

            if (device == null)
            {
                _logger.LogError("Python Agent retornou resposta nula para dispositivo {DeviceId}", id);
                return Result<Device>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, "Resposta inválida do Python Agent")
                });
            }

            _logger.LogInformation("Dispositivo {DeviceId} obtido com sucesso", id);
            return Result<Device>.Ok(device);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao comunicar com Python Agent");
            return Result<Device>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com o Python Agent")
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<Device>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com o Python Agent")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao buscar dispositivo via Python Agent");
            return Result<Device>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.UnexpectedError, $"Erro inesperado: {ex.Message}")
            });
        }
    }

    public async Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId,
        string commandName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Executando comando {Command} no dispositivo {DeviceId} via Python Agent", commandName, deviceId);

            var request = new CommandExecutionRequest
            {
                DeviceId = deviceId,
                Command = commandName,
                Parameters = parameters
            };

            var response = await _httpClient.PostAsJsonAsync("/device/execute", request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Python Agent retornou erro {StatusCode}: {Content}", response.StatusCode, errorContent);

                return Result<CommandExecutionResult>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, $"Erro ao executar comando: {response.ReasonPhrase}")
                });
            }

            var result = await response.Content.ReadFromJsonAsync<CommandExecutionResult>(cancellationToken);

            if (result == null)
            {
                _logger.LogError("Python Agent retornou resposta nula");
                return Result<CommandExecutionResult>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, "Resposta inválida do Python Agent")
                });
            }

            if (result.Success)
            {
                _logger.LogInformation("Comando {Command} executado com sucesso no dispositivo {DeviceId}", commandName, deviceId);
            }
            else
            {
                _logger.LogWarning("Comando {Command} falhou no dispositivo {DeviceId}: {Error}", commandName, deviceId, result.Error);
            }

            return Result<CommandExecutionResult>.Ok(result);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao comunicar com Python Agent");
            return Result<CommandExecutionResult>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com o Python Agent")
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<CommandExecutionResult>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com o Python Agent")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao executar comando via Python Agent");
            return Result<CommandExecutionResult>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.UnexpectedError, $"Erro inesperado: {ex.Message}")
            });
        }
    }
}

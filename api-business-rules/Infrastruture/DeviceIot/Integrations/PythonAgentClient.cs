using System.Text.Json;
using System.Text.Json.Serialization;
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
                    new ErrorDetail(ErrorCodes.AgentError, $"Could not load devices: {response.ReasonPhrase}")
                });
            }

            var deviceList = await response.Content.ReadFromJsonAsync<DeviceList>(cancellationToken);

            if (deviceList == null)
            {
                _logger.LogError("Python Agent retornou resposta nula para lista de dispositivos");
                return Result<DeviceList>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, "Invalid device agent response")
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
                new ErrorDetail(ErrorCodes.NetworkError, "Device agent unreachable")
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<DeviceList>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.Timeout, "Device agent timed out")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao buscar dispositivos via Python Agent");
            return Result<DeviceList>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.UnexpectedError, "Unexpected agent error")
            });
        }
    }

    public async Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando dispositivo {DeviceId} do Python Agent", id);

            var response = await _httpClient.GetAsync($"/devices/{Uri.EscapeDataString(id)}", cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Dispositivo {DeviceId} não encontrado", id);
                return Result<Device>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.DeviceNotFound, $"Device {id} not found")
                });
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Python Agent retornou erro {StatusCode}: {Content}", response.StatusCode, errorContent);

                return Result<Device>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, $"Could not load device: {response.ReasonPhrase}")
                });
            }

            var device = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);

            if (device == null)
            {
                _logger.LogError("Python Agent retornou resposta nula para dispositivo {DeviceId}", id);
                return Result<Device>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, "Invalid device agent response")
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
                new ErrorDetail(ErrorCodes.NetworkError, "Device agent unreachable")
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<Device>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.Timeout, "Device agent timed out")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao buscar dispositivo via Python Agent");
            return Result<Device>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.UnexpectedError, "Unexpected agent error")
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
                    new ErrorDetail((int)response.StatusCode switch {
                        422 => ErrorCodes.InvalidParameter,
                        503 => ErrorCodes.NetworkError,
                        504 => ErrorCodes.Timeout,
                        _ => ErrorCodes.AgentError
                    }, $"Command failed: {response.ReasonPhrase}")
                });
            }

            var payload = await response.Content.ReadFromJsonAsync<AgentResponse>(cancellationToken);
            var result = payload?.Translate();

            if (result == null)
            {
                _logger.LogError("Python Agent retornou resposta nula");
                return Result<CommandExecutionResult>.Fail(new[]
                {
                    new ErrorDetail(ErrorCodes.AgentError, "Invalid device agent response")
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
                new ErrorDetail(ErrorCodes.NetworkError, "Device agent unreachable")
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao comunicar com Python Agent");
            return Result<CommandExecutionResult>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.Timeout, "Device agent timed out")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao executar comando via Python Agent");
            return Result<CommandExecutionResult>.Fail(new[]
            {
                new ErrorDetail(ErrorCodes.UnexpectedError, "Unexpected agent error")
            });
        }
    }
}

internal record AgentResponse(bool Success, JsonElement? Data, string? Response, JsonElement? Error,
    [property: JsonPropertyName("execution_time_ms")] int? ExecutionTimeMs)
{
    public CommandExecutionResult Translate() => new()
    {
        Success = Success,
        Response = Response ?? Data?.ToString() ?? string.Empty,
        Data = Data,
        Error = Error is { ValueKind: JsonValueKind.Object } e && e.TryGetProperty("message", out var message)
            ? message.GetString() : Error?.ToString(),
        ExecutionTimeMs = ExecutionTimeMs
    };
}

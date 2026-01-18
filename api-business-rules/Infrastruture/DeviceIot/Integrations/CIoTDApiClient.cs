using System.Net.Http.Json;
using Core.Common;
using Core.DeviceIot.Abstractions;
using Core.DeviceIot.Models;
using Microsoft.Extensions.Logging;

namespace Infrastruture.DeviceIot.Integrations;

/// <summary>
/// Cliente HTTP para comunicação com a API CIoTD (Community IoT Device).
/// Implementa operações CRUD de dispositivos IoT na plataforma externa.
/// </summary>
public class CIoTDApiClient : ICIoTDApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CIoTDApiClient> _logger;

    /// <summary>
    /// Inicializa uma nova instância do cliente CIoTD API.
    /// </summary>
    /// <param name="httpClient">Cliente HTTP configurado com URL base e políticas de resiliência.</param>
    /// <param name="logger">Logger para registro de operações e erros.</param>
    public CIoTDApiClient(HttpClient httpClient, ILogger<CIoTDApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<DeviceList>> GetDevicesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando lista de dispositivos da CIoTD API");
            
            var response = await _httpClient.GetAsync("/device", cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<DeviceList>(response);
            }

            var deviceList = await response.Content.ReadFromJsonAsync<DeviceList>(cancellationToken);
            
            _logger.LogInformation("Lista de dispositivos obtida com sucesso. Total: {Count}", 
                deviceList?.Identifiers?.Count ?? 0);
            
            return Result<DeviceList>.Ok(deviceList ?? new DeviceList());
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao buscar dispositivos da CIoTD API");
            return Result<DeviceList>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com a API CIoTD") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao buscar dispositivos da CIoTD API");
            return Result<DeviceList>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com a API CIoTD") 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao buscar dispositivos da CIoTD API");
            return Result<DeviceList>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.UnexpectedError, "Erro inesperado ao buscar dispositivos") 
            });
        }
    }

    /// <inheritdoc />
    public async Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Buscando dispositivo {DeviceId} da CIoTD API", id);
            
            var response = await _httpClient.GetAsync($"/device/{id}", cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Dispositivo {DeviceId} não encontrado na CIoTD API", id);
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {id} não encontrado") 
                });
            }
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<Device>(response);
            }

            var device = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);
            
            if (device == null)
            {
                _logger.LogWarning("Resposta da API CIoTD para dispositivo {DeviceId} está vazia", id);
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.ApiError, "Resposta da API está vazia") 
                });
            }
            
            _logger.LogInformation("Dispositivo {DeviceId} obtido com sucesso", id);
            return Result<Device>.Ok(device);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao buscar dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com a API CIoTD") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao buscar dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com a API CIoTD") 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao buscar dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.UnexpectedError, "Erro inesperado ao buscar dispositivo") 
            });
        }
    }

    /// <inheritdoc />
    public async Task<Result<Device>> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Criando dispositivo {DeviceId} na CIoTD API", device.Identifier);
            
            var response = await _httpClient.PostAsJsonAsync("/device", device, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<Device>(response);
            }

            var createdDevice = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);
            
            if (createdDevice == null)
            {
                _logger.LogWarning("Resposta da API CIoTD para criação de dispositivo está vazia");
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.ApiError, "Resposta da API está vazia") 
                });
            }
            
            _logger.LogInformation("Dispositivo {DeviceId} criado com sucesso", createdDevice.Identifier);
            return Result<Device>.Ok(createdDevice);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao criar dispositivo na CIoTD API");
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com a API CIoTD") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao criar dispositivo na CIoTD API");
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com a API CIoTD") 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao criar dispositivo na CIoTD API");
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.UnexpectedError, "Erro inesperado ao criar dispositivo") 
            });
        }
    }

    /// <inheritdoc />
    public async Task<Result<Device>> UpdateDeviceAsync(string id, Device device, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Atualizando dispositivo {DeviceId} na CIoTD API", id);
            
            var response = await _httpClient.PutAsJsonAsync($"/device/{id}", device, cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Dispositivo {DeviceId} não encontrado na CIoTD API", id);
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {id} não encontrado") 
                });
            }
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<Device>(response);
            }

            var updatedDevice = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);
            
            if (updatedDevice == null)
            {
                _logger.LogWarning("Resposta da API CIoTD para atualização de dispositivo {DeviceId} está vazia", id);
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.ApiError, "Resposta da API está vazia") 
                });
            }
            
            _logger.LogInformation("Dispositivo {DeviceId} atualizado com sucesso", id);
            return Result<Device>.Ok(updatedDevice);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao atualizar dispositivo {DeviceId} na CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com a API CIoTD") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao atualizar dispositivo {DeviceId} na CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com a API CIoTD") 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao atualizar dispositivo {DeviceId} na CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.UnexpectedError, "Erro inesperado ao atualizar dispositivo") 
            });
        }
    }

    /// <inheritdoc />
    public async Task<Result<Device>> DeleteDeviceAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Removendo dispositivo {DeviceId} da CIoTD API", id);
            
            var response = await _httpClient.DeleteAsync($"/device/{id}", cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Dispositivo {DeviceId} não encontrado na CIoTD API", id);
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {id} não encontrado") 
                });
            }
            
            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponse<Device>(response);
            }

            var deletedDevice = await response.Content.ReadFromJsonAsync<Device>(cancellationToken);
            
            if (deletedDevice == null)
            {
                _logger.LogWarning("Resposta da API CIoTD para remoção de dispositivo {DeviceId} está vazia", id);
                return Result<Device>.Fail(new[] { 
                    new ErrorDetail(ErrorCodes.ApiError, "Resposta da API está vazia") 
                });
            }
            
            _logger.LogInformation("Dispositivo {DeviceId} removido com sucesso", id);
            return Result<Device>.Ok(deletedDevice);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro de rede ao remover dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com a API CIoTD") 
            });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout ao remover dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.Timeout, "Timeout na comunicação com a API CIoTD") 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao remover dispositivo {DeviceId} da CIoTD API", id);
            return Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.UnexpectedError, "Erro inesperado ao remover dispositivo") 
            });
        }
    }

    /// <summary>
    /// Trata respostas de erro HTTP da API CIoTD.
    /// </summary>
    /// <typeparam name="T">Tipo de retorno esperado.</typeparam>
    /// <param name="response">Resposta HTTP com erro.</param>
    /// <returns>Result com erro apropriado.</returns>
    private async Task<Result<T>> HandleErrorResponse<T>(HttpResponseMessage response)
    {
        var statusCode = (int)response.StatusCode;
        var content = await response.Content.ReadAsStringAsync();
        
        _logger.LogWarning("CIoTD API retornou erro {StatusCode}: {Content}", statusCode, content);
        
        var errorCode = statusCode >= 400 && statusCode < 500 
            ? ErrorCodes.ValidationError 
            : ErrorCodes.ApiError;
        
        return Result<T>.Fail(new[] { 
            new ErrorDetail(errorCode, $"Erro da API CIoTD ({statusCode}): {response.ReasonPhrase}") 
        });
    }
}

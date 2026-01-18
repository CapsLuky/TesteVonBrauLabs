using Core.Common;
using Core.DeviceIot.Abstractions;
using Core.DeviceIot.Models;
using Microsoft.Extensions.Logging;

namespace Core.DeviceIot.Services;

/// <summary>
/// Implementação do serviço de gerenciamento de dispositivos IoT.
/// Toda comunicação é feita através do Python Agent (FastAPI),
/// que fornece mock dos dados CIoTD e executa comandos via Telnet/TCP.
/// </summary>
public class DeviceService : IDeviceService
{
    private readonly IPythonAgentClient _pythonAgent;
    private readonly ILogger<DeviceService> _logger;

    public DeviceService(
        IPythonAgentClient pythonAgent,
        ILogger<DeviceService> logger)
    {
        _pythonAgent = pythonAgent;
        _logger = logger;
    }

    public async Task<Result<DeviceList>> GetAllDevicesAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando todos os dispositivos cadastrados via Python Agent");

        // Buscar dispositivos do Python Agent (mock interno)
        var result = await _pythonAgent.GetDevicesAsync(cancellationToken);
        
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Falha ao buscar dispositivos do Python Agent");
            return result;
        }

        _logger.LogInformation("Dispositivos obtidos com sucesso. Total: {Count}", 
            result.Value?.Identifiers?.Count ?? 0);
        
        return result;
    }

    public async Task<Result<Device>> GetDeviceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando dispositivo com ID: {DeviceId} via Python Agent", id);

        // Buscar dispositivo do Python Agent (mock interno)
        var result = await _pythonAgent.GetDeviceByIdAsync(id, cancellationToken);
        
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Falha ao buscar dispositivo {DeviceId} do Python Agent", id);
            return result;
        }

        _logger.LogInformation("Dispositivo {DeviceId} obtido com sucesso", id);
        return result;
    }
    
    public async Task<Result<Device>> CreateDeviceAsync(Device device, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Operação CreateDevice não suportada - usando mock estático");

        // Operação não suportada no mock do Python Agent
        return Result<Device>.Fail(new[] { 
            new ErrorDetail(ErrorCodes.NotSupported, "Operação de criação não suportada no mock") 
        });
    }

    public async Task<Result<Device?>> UpdateDeviceAsync(string id, Device device, string? userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Operação UpdateDevice não suportada - usando mock estático");

        // Operação não suportada no mock do Python Agent
        return Result<Device?>.Fail(new[] { 
            new ErrorDetail(ErrorCodes.NotSupported, "Operação de atualização não suportada no mock") 
        });
    }

    public async Task<Result<Device?>> DeleteDeviceAsync(string id, string? userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Operação DeleteDevice não suportada - usando mock estático");

        // Operação não suportada no mock do Python Agent
        return Result<Device?>.Fail(new[] { 
            new ErrorDetail(ErrorCodes.NotSupported, "Operação de remoção não suportada no mock") 
        });
    }

    public async Task<Result<CommandExecutionResult>> ExecuteCommandAsync(
        string deviceId,
        string commandName,
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Executando comando {Command} no dispositivo {DeviceId}",
            commandName,
            deviceId);

        // Validar se o deviceId não está vazio
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return Result<CommandExecutionResult>.Fail(new[] {
                new ErrorDetail(ErrorCodes.ValidationError, "Identificador do dispositivo é obrigatório")
            });
        }

        // Validar se o commandName não está vazio
        if (string.IsNullOrWhiteSpace(commandName))
        {
            return Result<CommandExecutionResult>.Fail(new[] {
                new ErrorDetail(ErrorCodes.ValidationError, "Nome do comando é obrigatório")
            });
        }

        // Validar se o dispositivo existe
        var deviceResult = await GetDeviceByIdAsync(deviceId, cancellationToken);

        if (!deviceResult.IsSuccess)
        {
            _logger.LogWarning("Dispositivo {DeviceId} não encontrado", deviceId);
            return Result<CommandExecutionResult>.Fail(new[] {
                new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {deviceId} não encontrado")
            });
        }

        var device = deviceResult.Value;

        // Validar se o comando existe no schema do dispositivo
        var commandDesc = device?.Commands?.FirstOrDefault(c => 
            c.Operation.Equals(commandName, StringComparison.OrdinalIgnoreCase));

        if (commandDesc == null)
        {
            _logger.LogWarning(
                "Comando {Command} não encontrado no dispositivo {DeviceId}",
                commandName,
                deviceId);
            return Result<CommandExecutionResult>.Fail(new[] {
                new ErrorDetail(ErrorCodes.CommandNotFound, $"Comando {commandName} não encontrado no dispositivo")
            });
        }

        // Validar parâmetros obrigatórios
        var requiredParams = commandDesc.Command?.Parameters?.Select(p => p.Name).ToList() ?? new List<string>();
        var providedParams = parameters?.Keys.ToList() ?? new List<string>();
        var missingParams = requiredParams.Except(providedParams, StringComparer.OrdinalIgnoreCase).ToList();

        if (missingParams.Any())
        {
            _logger.LogWarning(
                "Parâmetros obrigatórios ausentes para comando {Command}: {MissingParams}",
                commandName,
                string.Join(", ", missingParams));
            return Result<CommandExecutionResult>.Fail(new[] {
                new ErrorDetail(
                    ErrorCodes.MissingParameters,
                    $"Parâmetros obrigatórios ausentes: {string.Join(", ", missingParams)}")
            });
        }

        // Executar comando via Python Agent
        _logger.LogInformation(
            "Encaminhando comando {Command} para Python Agent",
            commandName);
        
        return await _pythonAgent.ExecuteCommandAsync(
            deviceId,
            commandName,
            parameters ?? new Dictionary<string, string>(),
            cancellationToken);
    }
}


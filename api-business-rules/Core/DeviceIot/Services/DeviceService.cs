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
    private readonly ICIoTDApiClient? _catalog;
    private readonly IPythonAgentClient _pythonAgent;
    private readonly ILogger<DeviceService> _logger;

    public DeviceService(
        IPythonAgentClient pythonAgent,
        ILogger<DeviceService> logger, ICIoTDApiClient? catalog = null)
    {
        _pythonAgent = pythonAgent;
        _logger = logger;
        _catalog = catalog;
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
        var error = string.IsNullOrWhiteSpace(device.Identifier) ? "Device identifier is required"
            : string.IsNullOrWhiteSpace(device.Description) ? "Device description is required"
            : string.IsNullOrWhiteSpace(device.Manufacturer) ? "Device manufacturer is required" : null;
        if (error != null) return Result<Device>.Fail([new(ErrorCodes.ValidationError, error)]);
        if (_catalog != null) return await _catalog.CreateDeviceAsync(device, cancellationToken);
        return Result<Device>.Fail([new(ErrorCodes.NotSupported, "The demo catalog is read-only.")]);
    }

    public async Task<Result<Device?>> UpdateDeviceAsync(string id, Device device, string? userId, CancellationToken cancellationToken = default)
    {
        if (_catalog != null)
        {
            var existing = await GetDeviceByIdAsync(id, cancellationToken);
            if (!existing.IsSuccess) return Result<Device?>.Fail(existing.Errors);
            var result = await _catalog.UpdateDeviceAsync(id, device, cancellationToken);
            return result.IsSuccess ? Result<Device?>.Ok(result.Value) : Result<Device?>.Fail(result.Errors);
        }
        return Result<Device?>.Fail([new(ErrorCodes.NotSupported, "The demo catalog is read-only.")]);
    }

    public async Task<Result<Device?>> DeleteDeviceAsync(string id, string? userId, CancellationToken cancellationToken = default)
    {
        if (_catalog != null)
        {
            var existing = await GetDeviceByIdAsync(id, cancellationToken);
            if (!existing.IsSuccess) return Result<Device?>.Fail(existing.Errors);
            var result = await _catalog.DeleteDeviceAsync(id, cancellationToken);
            return result.IsSuccess ? Result<Device?>.Ok(result.Value) : Result<Device?>.Fail(result.Errors);
        }
        return Result<Device?>.Fail([new(ErrorCodes.NotSupported, "The demo catalog is read-only.")]);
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
                new ErrorDetail(ErrorCodes.ValidationError, "Device identifier is required")
            });
        }

        // Validar se o commandName não está vazio
        if (string.IsNullOrWhiteSpace(commandName))
        {
            return Result<CommandExecutionResult>.Fail(new[] {
                new ErrorDetail(ErrorCodes.ValidationError, "Command name is required")
            });
        }

        // Validar se o dispositivo existe
        var deviceResult = await GetDeviceByIdAsync(deviceId, cancellationToken);

        if (!deviceResult.IsSuccess)
        {
            return Result<CommandExecutionResult>.Fail(deviceResult.Errors);
        }

        var device = deviceResult.Value;
        if (device?.Available == false)
            return Result<CommandExecutionResult>.Fail([new(ErrorCodes.NetworkError, "Device unavailable")]);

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
                new ErrorDetail(ErrorCodes.CommandNotFound, $"Command {commandName} not found on this device")
            });
        }

        var schema = commandDesc.Command.Parameters;
        parameters ??= [];
        var missing = schema.Where(p => p.Required && !parameters.ContainsKey(p.Name)).Select(p => p.Name).ToList();
        if (missing.Count > 0)
            return Result<CommandExecutionResult>.Fail([new(ErrorCodes.MissingParameters,
                $"Missing required parameters: {string.Join(", ", missing)}")]);

        foreach (var (key, value) in parameters)
        {
            var field = schema.SingleOrDefault(p => p.Name == key);
            if (field == null || string.IsNullOrWhiteSpace(value)
                || (field.Options is { Count: > 0 } && !field.Options.Contains(value))
                || (field.Type == "integer" && (!int.TryParse(value, out var n) || n.ToString() != value
                    || n < field.Minimum || n > field.Maximum))
                || (field.Type == "time" && !TimeOnly.TryParseExact(value, "HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _)))
                return Result<CommandExecutionResult>.Fail([new(ErrorCodes.InvalidParameter, "Invalid command parameter")]);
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


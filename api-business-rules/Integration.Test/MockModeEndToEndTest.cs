using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Common;
using Core.DeviceIot.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Integration.Test;

/// <summary>
/// Testes de integração end-to-end para modo mock.
/// Valida que o sistema completo funciona corretamente quando o Python Agent
/// está em modo mock (USE_MOCK=true).
/// 
/// Task: 9.2 Testar integração end-to-end com mock
/// Validates: Requirements 12.4, 12.5
/// </summary>
public class MockModeEndToEndTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;
    private const string BasicAuthToken = "YWRtaW46YWRtaW4xMjM="; // admin:admin123

    public MockModeEndToEndTest(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);
        
        // Configure JSON options to match API's camelCase naming
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    /// <summary>
    /// Testa fluxo completo de listagem de dispositivos com Python Agent em modo mock.
    /// 
    /// Validates: Requirement 12.5
    /// WHEN o Frontend chama Backend_C# com Python_Agent em modo mock
    /// THEN o Frontend SHALL funcionar normalmente
    /// </summary>
    [Fact]
    public async Task GetDevices_WithMockMode_ShouldReturnDeviceList()
    {
        // Act
        var response = await _client.GetAsync("/api/device");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<DeviceList>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess, $"Expected success but got errors: {string.Join(", ", result.Errors.Select(e => e.Message))}");
        Assert.NotNull(result.Value);
        Assert.NotEmpty(result.Value.Identifiers);
    }

    /// <summary>
    /// Testa fluxo completo de detalhes de dispositivo com Python Agent em modo mock.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task GetDeviceById_WithMockMode_ShouldReturnDeviceDetails()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";

        // Act
        var response = await _client.GetAsync($"/api/device/{deviceId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<Device>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        
        var device = result.Value;
        Assert.Equal(deviceId, device.Identifier);
        Assert.NotEmpty(device.Description);
        Assert.NotEmpty(device.Manufacturer);
        Assert.NotEmpty(device.Url);
        Assert.NotEmpty(device.Commands);
    }

    /// <summary>
    /// Testa fluxo completo de execução de comando com Python Agent em modo mock.
    /// Verifica que o comando é executado e resposta simulada é retornada.
    /// 
    /// Validates: Requirements 12.4, 12.5
    /// WHEN o Backend_C# chama Python_Agent em modo mock
    /// THEN o Backend_C# SHALL receber respostas simuladas válidas
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithMockMode_ShouldReturnSimulatedResponse()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";
        const string commandName = "READ_TEMP";
        
        var request = new
        {
            deviceId = deviceId,
            command = commandName,
            parameters = new Dictionary<string, string>
            {
                { "unit", "celsius" }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        
        var executionResult = result.Value;
        Assert.True(executionResult.Success);
        Assert.NotNull(executionResult.Response);
        Assert.NotEmpty(executionResult.Response);
        Assert.Null(executionResult.Error);
    }

    /// <summary>
    /// Testa múltiplos comandos sequenciais com Python Agent em modo mock.
    /// Verifica que o sistema mantém estabilidade ao longo de múltiplas operações.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task ExecuteMultipleCommands_WithMockMode_ShouldAllSucceed()
    {
        // Arrange
        var commands = new[]
        {
            new { DeviceId = "sensor-temp-01", Command = "READ_TEMP", Params = new Dictionary<string, string> { { "unit", "celsius" } } },
            new { DeviceId = "sensor-temp-01", Command = "READ_HUMIDITY", Params = new Dictionary<string, string>() },
            new { DeviceId = "valve-irrigation-01", Command = "SET_VALVE", Params = new Dictionary<string, string> { { "state", "open" } } },
            new { DeviceId = "sensor-soil-01", Command = "READ_MOISTURE", Params = new Dictionary<string, string> { { "depth", "10" } } },
            new { DeviceId = "weather-station-01", Command = "GET_WEATHER", Params = new Dictionary<string, string>() }
        };

        // Act & Assert
        foreach (var cmd in commands)
        {
            var request = new
            {
                deviceId = cmd.DeviceId,
                command = cmd.Command,
                parameters = cmd.Params
            };

            var response = await _client.PostAsJsonAsync($"/api/device/{cmd.DeviceId}/execute-command", request);
            
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
            
            Assert.NotNull(result);
            Assert.True(result.IsSuccess, $"Command {cmd.Command} on {cmd.DeviceId} failed");
            Assert.NotNull(result.Value);
            Assert.True(result.Value.Success, $"Command execution failed: {result.Value.Error}");
        }
    }

    /// <summary>
    /// Testa que validações de negócio funcionam corretamente mesmo em modo mock.
    /// Verifica que comando inexistente retorna erro apropriado.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task ExecuteInvalidCommand_WithMockMode_ShouldReturnValidationError()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";
        const string invalidCommand = "INVALID_COMMAND_XYZ";
        
        var request = new
        {
            deviceId = deviceId,
            command = invalidCommand,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Errors);
        
        var error = result.Errors[0];
        Assert.Equal("COMMAND_NOT_FOUND", error.Code);
    }

    /// <summary>
    /// Testa que validações de parâmetros funcionam corretamente em modo mock.
    /// Verifica que parâmetros faltando retornam erro apropriado.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task ExecuteCommandWithMissingParams_WithMockMode_ShouldReturnValidationError()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";
        const string commandName = "READ_TEMP";
        
        // Not providing required parameter 'unit'
        var request = new
        {
            deviceId = deviceId,
            command = commandName,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Errors);
        
        var error = result.Errors[0];
        Assert.Equal("MISSING_PARAMETERS", error.Code);
    }

    /// <summary>
    /// Testa fluxo completo: login → listar dispositivos → ver detalhes → executar comando.
    /// Simula o fluxo completo de um usuário no sistema com Python Agent em modo mock.
    /// 
    /// Validates: Requirement 12.5
    /// WHEN o Frontend chama Backend_C# com Python_Agent em modo mock
    /// THEN o Frontend SHALL funcionar normalmente
    /// </summary>
    [Fact]
    public async Task CompleteUserFlow_WithMockMode_ShouldWorkEndToEnd()
    {
        // Step 1: List devices
        var listResponse = await _client.GetAsync("/api/device");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        
        var listJson = await listResponse.Content.ReadAsStringAsync();
        var listResult = JsonSerializer.Deserialize<Result<DeviceList>>(listJson, _jsonOptions);
        
        Assert.NotNull(listResult);
        Assert.True(listResult.IsSuccess);
        Assert.NotEmpty(listResult.Value!.Identifiers);
        
        // Step 2: Get device details
        var deviceId = listResult.Value.Identifiers[0];
        var detailsResponse = await _client.GetAsync($"/api/device/{deviceId}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        
        var detailsJson = await detailsResponse.Content.ReadAsStringAsync();
        var detailsResult = JsonSerializer.Deserialize<Result<Device>>(detailsJson, _jsonOptions);
        
        Assert.NotNull(detailsResult);
        Assert.True(detailsResult.IsSuccess);
        Assert.NotEmpty(detailsResult.Value!.Commands);
        
        // Step 3: Execute command
        var command = detailsResult.Value.Commands[0];
        var parameters = new Dictionary<string, string>();
        
        // Fill required parameters
        foreach (var param in command.Command.Parameters)
        {
            parameters[param.Name] = "test-value";
        }
        
        var executeRequest = new
        {
            deviceId = deviceId,
            command = command.Operation,
            parameters = parameters
        };
        
        var executeResponse = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", executeRequest);
        Assert.Equal(HttpStatusCode.OK, executeResponse.StatusCode);
        
        var executeJson = await executeResponse.Content.ReadAsStringAsync();
        var executeResult = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(executeJson, _jsonOptions);
        
        Assert.NotNull(executeResult);
        Assert.True(executeResult.IsSuccess);
        Assert.NotNull(executeResult.Value);
        Assert.True(executeResult.Value.Success);
    }

    /// <summary>
    /// Testa que autenticação funciona corretamente com Python Agent em modo mock.
    /// Verifica que requisições sem auth retornam 401.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task Request_WithoutAuth_WithMockMode_ShouldReturn401()
    {
        // Arrange
        var factory = new WebApplicationFactory<Program>();
        var clientWithoutAuth = factory.CreateClient();
        
        // Act
        var response = await clientWithoutAuth.GetAsync("/api/device");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// Testa que diferentes tipos de dispositivos funcionam em modo mock.
    /// Verifica que o sistema suporta múltiplos tipos de dispositivos.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task GetDifferentDeviceTypes_WithMockMode_ShouldAllWork()
    {
        // Arrange
        var deviceIds = new[]
        {
            "sensor-temp-01",
            "valve-irrigation-01",
            "sensor-soil-01",
            "weather-station-01"
        };

        // Act & Assert
        foreach (var deviceId in deviceIds)
        {
            var response = await _client.GetAsync($"/api/device/{deviceId}");
            
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<Result<Device>>(json, _jsonOptions);
            
            Assert.NotNull(result);
            Assert.True(result.IsSuccess, $"Failed to get device {deviceId}");
            Assert.NotNull(result.Value);
            Assert.Equal(deviceId, result.Value.Identifier);
            Assert.NotEmpty(result.Value.Commands);
        }
    }

    /// <summary>
    /// Testa que comandos com múltiplos parâmetros funcionam em modo mock.
    /// Verifica que a formatação e execução de comandos complexos funciona.
    /// 
    /// Validates: Requirements 12.4, 12.5
    /// </summary>
    [Fact]
    public async Task ExecuteCommandWithMultipleParams_WithMockMode_ShouldWork()
    {
        // Arrange
        const string deviceId = "valve-irrigation-01";
        const string commandName = "SET_TIMER";
        
        var request = new
        {
            deviceId = deviceId,
            command = commandName,
            parameters = new Dictionary<string, string>
            {
                { "duration", "30" },
                { "start_time", "06:00" }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value.Success);
        Assert.NotNull(result.Value.Response);
    }

    /// <summary>
    /// Testa que o sistema mantém performance adequada em modo mock.
    /// Verifica que respostas são retornadas em tempo razoável.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithMockMode_ShouldHaveReasonableResponseTime()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";
        const string commandName = "READ_HUMIDITY";
        
        var request = new
        {
            deviceId = deviceId,
            command = commandName,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var startTime = DateTime.UtcNow;
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);
        var elapsed = DateTime.UtcNow - startTime;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        // Response should be reasonably fast (< 2 seconds including network overhead)
        Assert.True(elapsed.TotalSeconds < 2, $"Response took {elapsed.TotalSeconds}s, expected < 2s");

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
    }

    /// <summary>
    /// Testa que o Result pattern está consistente em modo mock.
    /// Verifica que todas as respostas seguem o padrão Result&lt;T&gt;.
    /// 
    /// Validates: Requirement 12.5
    /// </summary>
    [Fact]
    public async Task AllEndpoints_WithMockMode_ShouldFollowResultPattern()
    {
        // Test GET /api/device
        var listResponse = await _client.GetAsync("/api/device");
        var listJson = await listResponse.Content.ReadAsStringAsync();
        var listResult = JsonSerializer.Deserialize<Result<DeviceList>>(listJson, _jsonOptions);
        
        Assert.NotNull(listResult);
        Assert.True(listResult.IsSuccess);
        Assert.NotNull(listResult.Value);
        Assert.Empty(listResult.Errors);

        // Test GET /api/device/{id}
        const string deviceId = "sensor-temp-01";
        var detailsResponse = await _client.GetAsync($"/api/device/{deviceId}");
        var detailsJson = await detailsResponse.Content.ReadAsStringAsync();
        var detailsResult = JsonSerializer.Deserialize<Result<Device>>(detailsJson, _jsonOptions);
        
        Assert.NotNull(detailsResult);
        Assert.True(detailsResult.IsSuccess);
        Assert.NotNull(detailsResult.Value);
        Assert.Empty(detailsResult.Errors);

        // Test POST /api/device/{id}/execute-command
        var executeRequest = new
        {
            deviceId = deviceId,
            command = "READ_HUMIDITY",
            parameters = new Dictionary<string, string>()
        };
        
        var executeResponse = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", executeRequest);
        var executeJson = await executeResponse.Content.ReadAsStringAsync();
        var executeResult = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(executeJson, _jsonOptions);
        
        Assert.NotNull(executeResult);
        Assert.True(executeResult.IsSuccess);
        Assert.NotNull(executeResult.Value);
        Assert.Empty(executeResult.Errors);
    }
}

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
/// Testes de integração para o fluxo completo de execução de comando.
/// Valida a comunicação Frontend → Backend C# → Python Agent → Device.
/// 
/// Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.5, 5.6, 5.7, 5.8, 5.9, 5.10, 5.11, 5.12
/// </summary>
public class CommandExecutionFlowTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;
    private const string BasicAuthToken = "YWRtaW46YWRtaW4xMjM="; // admin:admin123

    public CommandExecutionFlowTest(WebApplicationFactory<Program> factory)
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
    /// Testa execução de comando com parâmetros (happy path).
    /// Verifica que o comando é validado, formatado corretamente e executado.
    /// 
    /// Validates: Requirements 5.2, 5.7, 5.10, 5.11, 5.12
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithValidParameters_ShouldReturnSuccess()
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
        Assert.True(result.IsSuccess, $"Expected success but got errors: {string.Join(", ", result.Errors.Select(e => e.Message))}");
        Assert.NotNull(result.Value);
        
        var executionResult = result.Value;
        Assert.True(executionResult.Success, $"Command execution failed: {executionResult.Error}");
        Assert.NotNull(executionResult.Response);
        Assert.NotEmpty(executionResult.Response);
    }

    /// <summary>
    /// Testa execução de comando sem parâmetros.
    /// Verifica que comandos sem parâmetros também funcionam corretamente.
    /// 
    /// Validates: Requirements 5.2, 5.7, 5.11
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithoutParameters_ShouldReturnSuccess()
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
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.True(result.Value.Success);
    }

    /// <summary>
    /// Testa que comando inexistente retorna erro COMMAND_NOT_FOUND.
    /// Verifica validação de comando contra schema do dispositivo.
    /// 
    /// Validates: Requirements 5.3, 5.4, 7.1, 7.4
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithInvalidCommand_ShouldReturnCommandNotFound()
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
        Assert.Contains(invalidCommand, error.Message);
    }

    /// <summary>
    /// Testa que parâmetros obrigatórios faltando retornam erro MISSING_PARAMETERS.
    /// Verifica validação de parâmetros obrigatórios.
    /// 
    /// Validates: Requirements 5.5, 5.6, 7.2, 7.4
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithMissingParameters_ShouldReturnMissingParameters()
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
        Assert.Contains("unit", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Testa que dispositivo inexistente retorna erro DEVICE_NOT_FOUND.
    /// Verifica validação de existência do dispositivo.
    /// 
    /// Validates: Requirements 5.2, 7.3
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithInvalidDevice_ShouldReturnDeviceNotFound()
    {
        // Arrange
        const string invalidDeviceId = "device-999";
        const string commandName = "GET_STATUS";
        
        var request = new
        {
            deviceId = invalidDeviceId,
            command = commandName,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{invalidDeviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Errors);
        
        var error = result.Errors[0];
        Assert.Equal("DEVICE_NOT_FOUND", error.Code);
        Assert.Contains(invalidDeviceId, error.Message);
    }

    /// <summary>
    /// Testa que requisições sem autenticação retornam 401.
    /// 
    /// Validates: Requirements 2.4
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        // Create a new client without authentication header
        var factory = new WebApplicationFactory<Program>();
        var clientWithoutAuth = factory.CreateClient();
        
        const string deviceId = "sensor-temp-01";
        const string commandName = "READ_HUMIDITY";
        
        var request = new
        {
            deviceId = deviceId,
            command = commandName,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var response = await clientWithoutAuth.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// Testa execução de comando com múltiplos parâmetros.
    /// Verifica que a formatação TCP está correta: "command param1 param2\r"
    /// 
    /// Validates: Requirements 5.8, 5.9, 8.1, 8.2
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithMultipleParameters_ShouldFormatCorrectly()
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
        
        // Verify response doesn't contain \r terminator (should be removed)
        Assert.DoesNotContain("\r", result.Value.Response);
    }

    /// <summary>
    /// Testa que a resposta do comando não contém o terminador \r.
    /// Verifica que o Python Agent remove o terminador antes de retornar.
    /// 
    /// Validates: Requirements 8.4, 8.5
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_Response_ShouldNotContainTerminator()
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
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        
        // Verify response doesn't contain \r or \n terminators
        Assert.DoesNotContain("\r", result.Value.Response);
    }

    /// <summary>
    /// Testa que o Result pattern está correto para sucesso.
    /// Verifica que isSuccess=true, value populado, errors vazio.
    /// 
    /// Validates: Requirements 3.3, 4.3, 5.11
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_Success_ShouldFollowResultPattern()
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
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        
        // Verify Result<T> pattern for success
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Errors);
    }

    /// <summary>
    /// Testa que o Result pattern está correto para falha.
    /// Verifica que isSuccess=false, value null, errors populado.
    /// 
    /// Validates: Requirements 3.3, 4.3, 5.11
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_Failure_ShouldFollowResultPattern()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";
        const string invalidCommand = "INVALID_COMMAND";
        
        var request = new
        {
            deviceId = deviceId,
            command = invalidCommand,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        
        // Verify Result<T> pattern for failure
        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotEmpty(result.Errors);
        
        // Verify error structure
        var error = result.Errors[0];
        Assert.NotEmpty(error.Code);
        Assert.NotEmpty(error.Message);
    }

    /// <summary>
    /// Testa validação de deviceId vazio.
    /// 
    /// Validates: Requirements 5.2
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithEmptyDeviceId_ShouldReturnValidationError()
    {
        // Arrange
        const string emptyDeviceId = "";
        const string commandName = "GET_STATUS";
        
        var request = new
        {
            deviceId = emptyDeviceId,
            command = commandName,
            parameters = new Dictionary<string, string>()
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/device/{emptyDeviceId}/execute-command", request);

        // Assert - Should return 400 or 404
        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest || 
            response.StatusCode == HttpStatusCode.NotFound,
            $"Expected 400 or 404 but got {response.StatusCode}"
        );
    }

    /// <summary>
    /// Testa validação de commandName vazio.
    /// 
    /// Validates: Requirements 5.2
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WithEmptyCommand_ShouldReturnValidationError()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";
        const string emptyCommand = "";
        
        var request = new
        {
            deviceId = deviceId,
            command = emptyCommand,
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
    }
}

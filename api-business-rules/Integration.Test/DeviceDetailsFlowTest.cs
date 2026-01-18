using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Core.Common;
using Core.DeviceIot.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Integration.Test;

/// <summary>
/// Testes de integração para o fluxo de detalhes de dispositivo.
/// Valida a comunicação Frontend → Backend C# → Python Agent.
/// 
/// Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6
/// </summary>
public class DeviceDetailsFlowTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;
    private const string BasicAuthToken = "YWRtaW46YWRtaW4xMjM="; // admin:admin123

    public DeviceDetailsFlowTest(WebApplicationFactory<Program> factory)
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
    /// Testa que GET /api/device/{id} retorna detalhes completos do dispositivo.
    /// 
    /// Validates: Requirements 4.1, 4.2, 4.3, 4.4
    /// </summary>
    [Fact]
    public async Task GetDeviceById_WhenDeviceExists_ShouldReturnCompleteDetails()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";

        // Act
        var response = await _client.GetAsync($"/api/device/{deviceId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<Device>>(json, _jsonOptions);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        var device = result.Value;
        
        // Verify all required fields are present
        Assert.Equal(deviceId, device.Identifier);
        Assert.NotEmpty(device.Description);
        Assert.NotEmpty(device.Manufacturer);
        Assert.NotEmpty(device.Url);
        Assert.NotNull(device.Commands);
        Assert.NotEmpty(device.Commands);

        // Verify command structure
        var command = device.Commands[0];
        Assert.NotEmpty(command.Description);
        Assert.NotNull(command.Command);
        Assert.NotEmpty(command.Command.CommandString);
        Assert.NotNull(command.Command.Parameters);
    }

    /// <summary>
    /// Testa que GET /api/device/{id} retorna 404 para dispositivo inexistente.
    /// 
    /// Validates: Requirements 4.5, 4.6
    /// </summary>
    [Fact]
    public async Task GetDeviceById_WhenDeviceNotFound_ShouldReturn404WithError()
    {
        // Arrange
        const string deviceId = "device-999";

        // Act
        var response = await _client.GetAsync($"/api/device/{deviceId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<Device>>(json, _jsonOptions);
        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotEmpty(result.Errors);

        var error = result.Errors[0];
        Assert.Equal("DEVICE_NOT_FOUND", error.Code);
        Assert.Contains(deviceId, error.Message);
    }

    /// <summary>
    /// Testa que GET /api/device retorna lista de dispositivos.
    /// 
    /// Validates: Requirements 4.1, 4.2
    /// </summary>
    [Fact]
    public async Task GetDevices_ShouldReturnDeviceList()
    {
        // Act
        var response = await _client.GetAsync("/api/device");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<DeviceList>>(json, _jsonOptions);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotEmpty(result.Value.Identifiers);
    }

    /// <summary>
    /// Testa que requisições sem autenticação retornam 401.
    /// 
    /// Validates: Requirements 2.4
    /// </summary>
    [Fact]
    public async Task GetDeviceById_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        var clientWithoutAuth = new HttpClient { BaseAddress = _client.BaseAddress };
        const string deviceId = "sensor-temp-01";

        // Act
        var response = await clientWithoutAuth.GetAsync($"/api/device/{deviceId}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// Testa que todos os dispositivos retornados têm comandos com parâmetros.
    /// 
    /// Validates: Requirements 4.4
    /// </summary>
    [Fact]
    public async Task GetDeviceById_ShouldReturnCommandsWithParameters()
    {
        // Arrange
        const string deviceId = "sensor-temp-01";

        // Act
        var response = await _client.GetAsync($"/api/device/{deviceId}");
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<Device>>(json, _jsonOptions);

        // Assert
        Assert.NotNull(result.Value);
        var device = result.Value;

        // Find command with parameters
        var commandWithParams = device.Commands.FirstOrDefault(c => c.Command.Parameters.Count > 0);
        Assert.NotNull(commandWithParams);

        var parameter = commandWithParams.Command.Parameters[0];
        Assert.NotEmpty(parameter.Name);
        Assert.NotEmpty(parameter.Description);
    }
}

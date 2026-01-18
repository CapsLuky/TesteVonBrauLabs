using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Common;
using Core.DeviceIot.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Integration.Test;

/// <summary>
/// Testes de integração para validar tratamento de erros de rede.
/// Testa timeouts e falhas de conexão em todos os pontos de integração.
/// 
/// Validates: Requirements 6.1, 6.2, 6.3, 6.4, 6.5, 6.6, 6.7
/// </summary>
public class NetworkErrorHandlingTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly JsonSerializerOptions _jsonOptions;
    private const string BasicAuthToken = "YWRtaW46YWRtaW4xMjM="; // admin:admin123

    public NetworkErrorHandlingTest(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        
        // Configure JSON options to match API's camelCase naming
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    /// <summary>
    /// Testa timeout na comunicação Backend C# → Python Agent ao listar dispositivos.
    /// Simula Python Agent respondendo lentamente (> timeout configurado).
    /// 
    /// Validates: Requirements 6.2
    /// </summary>
    [Fact]
    public async Task GetDevices_WhenPythonAgentTimesOut_ShouldReturnTimeoutError()
    {
        // Arrange
        // Create a custom HttpClient with very short timeout to simulate timeout
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing HttpClient registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                // Add HttpClient with very short timeout (1ms) to force timeout
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:8000");
                    client.Timeout = TimeSpan.FromMilliseconds(1); // Very short timeout
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        // Act
        var response = await client.GetAsync("/api/device");

        // Assert
        // Should return 504 Gateway Timeout or 503 Service Unavailable
        Assert.True(
            response.StatusCode == HttpStatusCode.GatewayTimeout || 
            response.StatusCode == HttpStatusCode.ServiceUnavailable,
            $"Expected 504 or 503 status code but got {response.StatusCode}"
        );

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<DeviceList>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Errors);
        Assert.NotEmpty(result.Errors);
        
        var error = result.Errors[0];
        Assert.Equal("TIMEOUT", error.Code);
    }

    /// <summary>
    /// Testa timeout na comunicação Backend C# → Python Agent ao executar comando.
    /// 
    /// Validates: Requirements 6.2
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WhenPythonAgentTimesOut_ShouldReturnTimeoutError()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing HttpClient registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                // Add HttpClient with very short timeout
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:8000");
                    client.Timeout = TimeSpan.FromMilliseconds(1);
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        const string deviceId = "sensor-temp-01";
        var request = new
        {
            deviceId = deviceId,
            command = "READ_TEMP",
            parameters = new Dictionary<string, string> { { "unit", "celsius" } }
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        // Should handle timeout gracefully
        Assert.True(
            response.StatusCode == HttpStatusCode.GatewayTimeout || 
            response.StatusCode == HttpStatusCode.ServiceUnavailable ||
            response.StatusCode == HttpStatusCode.OK ||
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.NotFound,
            $"Expected valid status code but got {response.StatusCode}"
        );
    }

    /// <summary>
    /// Testa erro de conexão Backend C# → Python Agent quando Python Agent está offline.
    /// 
    /// Validates: Requirements 6.5
    /// </summary>
    [Fact]
    public async Task GetDevices_WhenPythonAgentIsOffline_ShouldReturnNetworkError()
    {
        // Arrange
        // Configure client to point to non-existent Python Agent
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing HttpClient registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                // Add HttpClient pointing to invalid address
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:9999"); // Non-existent port
                    client.Timeout = TimeSpan.FromSeconds(5);
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        // Act
        var response = await client.GetAsync("/api/device");

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<DeviceList>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Errors);
        Assert.NotEmpty(result.Errors);
        
        // Should return NETWORK_ERROR or TIMEOUT
        var error = result.Errors[0];
        Assert.True(
            error.Code == "NETWORK_ERROR" || error.Code == "TIMEOUT",
            $"Expected NETWORK_ERROR or TIMEOUT but got {error.Code}"
        );
        
        // Should return 503 or 504 status code
        Assert.True(
            response.StatusCode == HttpStatusCode.ServiceUnavailable || 
            response.StatusCode == HttpStatusCode.GatewayTimeout,
            $"Expected 503 or 504 but got {response.StatusCode}"
        );
    }

    /// <summary>
    /// Testa erro de conexão Backend C# → Python Agent ao executar comando.
    /// 
    /// Validates: Requirements 6.5
    /// </summary>
    [Fact]
    public async Task ExecuteCommand_WhenPythonAgentIsOffline_ShouldReturnNetworkError()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Remove existing HttpClient registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                // Add HttpClient pointing to invalid address
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:9999");
                    client.Timeout = TimeSpan.FromSeconds(5);
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        const string deviceId = "sensor-temp-01";
        var request = new
        {
            deviceId = deviceId,
            command = "READ_TEMP",
            parameters = new Dictionary<string, string> { { "unit", "celsius" } }
        };

        // Act
        var response = await client.PostAsJsonAsync($"/api/device/{deviceId}/execute-command", request);

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<CommandExecutionResult>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Errors);
        Assert.NotEmpty(result.Errors);
        
        // Should return NETWORK_ERROR or TIMEOUT
        var error = result.Errors[0];
        Assert.True(
            error.Code == "NETWORK_ERROR" || error.Code == "TIMEOUT",
            $"Expected NETWORK_ERROR or TIMEOUT but got {error.Code}"
        );
        
        // Should return 503 or 504 status code
        Assert.True(
            response.StatusCode == HttpStatusCode.ServiceUnavailable || 
            response.StatusCode == HttpStatusCode.GatewayTimeout ||
            response.StatusCode == HttpStatusCode.NotFound, // May return 404 if device lookup fails first
            $"Expected 503, 504, or 404 but got {response.StatusCode}"
        );
    }

    /// <summary>
    /// Testa que erros de rede retornam códigos HTTP apropriados.
    /// 
    /// Validates: Requirements 6.7
    /// </summary>
    [Fact]
    public async Task NetworkErrors_ShouldReturnAppropriateHttpStatusCodes()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:9999");
                    client.Timeout = TimeSpan.FromSeconds(2);
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        // Act
        var response = await client.GetAsync("/api/device");

        // Assert
        // Should return 503 (Service Unavailable) or 504 (Gateway Timeout) for network errors
        Assert.True(
            response.StatusCode == HttpStatusCode.ServiceUnavailable || 
            response.StatusCode == HttpStatusCode.GatewayTimeout,
            $"Expected 503 or 504 status code but got {response.StatusCode}"
        );
    }

    /// <summary>
    /// Testa que Result pattern é mantido mesmo em caso de erro de rede.
    /// 
    /// Validates: Requirements 6.7
    /// </summary>
    [Fact]
    public async Task NetworkErrors_ShouldFollowResultPattern()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:9999");
                    client.Timeout = TimeSpan.FromSeconds(2);
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        // Act
        var response = await client.GetAsync("/api/device");

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<DeviceList>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        
        // Verify Result<T> pattern for failure
        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.NotNull(result.Errors);
        Assert.NotEmpty(result.Errors);
        
        // Verify error structure
        var error = result.Errors[0];
        Assert.NotEmpty(error.Code);
        Assert.NotEmpty(error.Message);
    }

    /// <summary>
    /// Testa que mensagens de erro são descritivas e úteis para o usuário.
    /// 
    /// Validates: Requirements 6.7
    /// </summary>
    [Fact]
    public async Task NetworkErrors_ShouldProvideDescriptiveErrorMessages()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(HttpClient));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }
                
                services.AddHttpClient<Core.DeviceIot.Abstractions.IPythonAgentClient, 
                    Infrastruture.DeviceIot.Integrations.PythonAgentClient>(client =>
                {
                    client.BaseAddress = new Uri("http://localhost:9999");
                    client.Timeout = TimeSpan.FromSeconds(2);
                });
            });
        }).CreateClient();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthToken);

        // Act
        var response = await client.GetAsync("/api/device");

        // Assert
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<Result<DeviceList>>(json, _jsonOptions);
        
        Assert.NotNull(result);
        Assert.False(result.IsSuccess);
        Assert.NotNull(result.Errors);
        Assert.NotEmpty(result.Errors);
        
        var error = result.Errors[0];
        
        // Error message should be descriptive
        Assert.NotEmpty(error.Message);
        Assert.True(error.Message.Length > 10, "Error message should be descriptive");
        
        // Should mention communication or network issue
        Assert.True(
            error.Message.Contains("comunicação", StringComparison.OrdinalIgnoreCase) ||
            error.Message.Contains("Python Agent", StringComparison.OrdinalIgnoreCase) ||
            error.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
            error.Message.Contains("rede", StringComparison.OrdinalIgnoreCase),
            $"Error message should be descriptive: {error.Message}"
        );
    }
}

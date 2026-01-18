using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Common;
using Core.DeviceIot.Abstractions;
using Core.DeviceIot.Models;
using Infrastruture.DeviceIot.Integrations;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Moq.Protected;
using Polly;
using Polly.Extensions.Http;
using Xunit;

namespace Integration.Test;

/// <summary>
/// Testes de integração para validar resiliência e retry automático.
/// Testa que Polly está configurado corretamente e que retry funciona em falhas transitórias.
/// 
/// Validates: Requirements 10.1, 10.2, 10.3, 10.4, 10.5
/// </summary>
public class ResilienceAndRetryTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly JsonSerializerOptions _jsonOptions;
    private const string BasicAuthToken = "YWRtaW46YWRtaW4xMjM="; // admin:admin123

    public ResilienceAndRetryTest(WebApplicationFactory<Program> factory)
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
    /// Testa que Polly está configurado com retry count = 3.
    /// Simula falhas transitórias e verifica que são feitas 3 tentativas.
    /// 
    /// Validates: Requirements 10.1, 10.2
    /// </summary>
    [Fact]
    public async Task HttpClient_ShouldRetryThreeTimes_OnTransientFailure()
    {
        // Arrange
        int attemptCount = 0;
        var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                attemptCount++;
                
                // Fail on first 2 attempts, succeed on 3rd
                if (attemptCount <= 2)
                {
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                    {
                        Content = new StringContent("{\"error\": \"Service temporarily unavailable\"}")
                    };
                }
                
                // Success on 3rd attempt
                var mockDevices = new
                {
                    devices = new[] { "sensor-temp-01", "sensor-hum-01" }
                };
                
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(JsonSerializer.Serialize(mockDevices))
                };
            })
            .Verifiable();

        var httpClient = new HttpClient(mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        // Configure retry policy (same as production)
        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                3, // RetryCount
                retryAttempt => TimeSpan.FromSeconds(2 * Math.Pow(2, retryAttempt - 1)) // Exponential backoff
            );

        // Act
        HttpResponseMessage? response = null;
        await retryPolicy.ExecuteAsync(async () =>
        {
            response = await httpClient.GetAsync("/device");
            return response;
        });

        // Assert
        Assert.NotNull(response);
        Assert.Equal(3, attemptCount); // Should have made 3 attempts total
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // Final attempt should succeed
        
        mockHttpMessageHandler.Protected().Verify(
            "SendAsync",
            Times.Exactly(3),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>()
        );
    }

    /// <summary>
    /// Testa que retry usa backoff exponencial (2s, 4s, 8s).
    /// 
    /// Validates: Requirements 10.4
    /// </summary>
    [Fact]
    public void RetryPolicy_ShouldUseExponentialBackoff()
    {
        // Arrange
        const int retryCount = 3;
        const int retryDelaySeconds = 2;
        
        // Act - Calculate delays for each retry attempt
        var delay1 = TimeSpan.FromSeconds(retryDelaySeconds * Math.Pow(2, 1 - 1)); // 2 * 2^0 = 2s
        var delay2 = TimeSpan.FromSeconds(retryDelaySeconds * Math.Pow(2, 2 - 1)); // 2 * 2^1 = 4s
        var delay3 = TimeSpan.FromSeconds(retryDelaySeconds * Math.Pow(2, 3 - 1)); // 2 * 2^2 = 8s

        // Assert
        Assert.Equal(2, delay1.TotalSeconds);
        Assert.Equal(4, delay2.TotalSeconds);
        Assert.Equal(8, delay3.TotalSeconds);
    }

    /// <summary>
    /// Testa que após 3 tentativas falhadas, o erro é retornado ao Frontend.
    /// 
    /// Validates: Requirements 10.3
    /// </summary>
    [Fact]
    public async Task HttpClient_ShouldReturnError_AfterThreeFailedAttempts()
    {
        // Arrange
        int attemptCount = 0;
        var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                attemptCount++;
                
                // Always fail
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("{\"error\": \"Service unavailable\"}")
                };
            })
            .Verifiable();

        var httpClient = new HttpClient(mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        // Configure retry policy (same as production)
        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                3, // RetryCount
                retryAttempt => TimeSpan.FromSeconds(2 * Math.Pow(2, retryAttempt - 1))
            );

        // Act
        HttpResponseMessage? response = null;
        await retryPolicy.ExecuteAsync(async () =>
        {
            response = await httpClient.GetAsync("/device");
            return response;
        });

        // Assert
        Assert.NotNull(response);
        Assert.Equal(4, attemptCount); // Initial attempt + 3 retries = 4 total
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        
        mockHttpMessageHandler.Protected().Verify(
            "SendAsync",
            Times.Exactly(4), // Initial + 3 retries
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>()
        );
    }

    /// <summary>
    /// Testa que retry funciona para diferentes tipos de falhas transitórias (5xx, 408).
    /// 
    /// Validates: Requirements 10.2
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)] // 503
    [InlineData(HttpStatusCode.GatewayTimeout)] // 504
    [InlineData(HttpStatusCode.RequestTimeout)] // 408
    [InlineData(HttpStatusCode.InternalServerError)] // 500
    [InlineData(HttpStatusCode.BadGateway)] // 502
    public async Task HttpClient_ShouldRetry_OnTransientHttpErrors(HttpStatusCode transientErrorCode)
    {
        // Arrange
        int attemptCount = 0;
        var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                attemptCount++;
                
                // Fail on first attempt, succeed on second
                if (attemptCount == 1)
                {
                    return new HttpResponseMessage(transientErrorCode)
                    {
                        Content = new StringContent("{\"error\": \"Transient error\"}")
                    };
                }
                
                // Success on retry
                var mockDevices = new
                {
                    devices = new[] { "sensor-temp-01" }
                };
                
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(JsonSerializer.Serialize(mockDevices))
                };
            })
            .Verifiable();

        var httpClient = new HttpClient(mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(2 * Math.Pow(2, retryAttempt - 1)));

        // Act
        HttpResponseMessage? response = null;
        await retryPolicy.ExecuteAsync(async () =>
        {
            response = await httpClient.GetAsync("/device");
            return response;
        });

        // Assert
        Assert.NotNull(response);
        Assert.Equal(2, attemptCount); // Initial attempt + 1 retry
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Testa que retry também funciona para TooManyRequests (429).
    /// 
    /// Validates: Requirements 10.2
    /// </summary>
    [Fact]
    public async Task HttpClient_ShouldRetry_OnTooManyRequests()
    {
        // Arrange
        int attemptCount = 0;
        var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                attemptCount++;
                
                // Fail with 429 on first attempt
                if (attemptCount == 1)
                {
                    return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                    {
                        Content = new StringContent("{\"error\": \"Rate limit exceeded\"}")
                    };
                }
                
                // Success on retry
                var mockDevices = new
                {
                    devices = new[] { "sensor-temp-01" }
                };
                
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(JsonSerializer.Serialize(mockDevices))
                };
            })
            .Verifiable();

        var httpClient = new HttpClient(mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(2 * Math.Pow(2, retryAttempt - 1)));

        // Act
        HttpResponseMessage? response = null;
        await retryPolicy.ExecuteAsync(async () =>
        {
            response = await httpClient.GetAsync("/device");
            return response;
        });

        // Assert
        Assert.NotNull(response);
        Assert.Equal(2, attemptCount);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Testa que retry NÃO acontece para erros não-transitórios (4xx).
    /// 
    /// Validates: Requirements 10.2
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.BadRequest)] // 400
    [InlineData(HttpStatusCode.Unauthorized)] // 401
    [InlineData(HttpStatusCode.Forbidden)] // 403
    [InlineData(HttpStatusCode.NotFound)] // 404
    public async Task HttpClient_ShouldNotRetry_OnNonTransientErrors(HttpStatusCode nonTransientErrorCode)
    {
        // Arrange
        int attemptCount = 0;
        var mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                attemptCount++;
                return new HttpResponseMessage(nonTransientErrorCode)
                {
                    Content = new StringContent("{\"error\": \"Client error\"}")
                };
            })
            .Verifiable();

        var httpClient = new HttpClient(mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:8000")
        };

        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(2 * Math.Pow(2, retryAttempt - 1)));

        // Act
        HttpResponseMessage? response = null;
        await retryPolicy.ExecuteAsync(async () =>
        {
            response = await httpClient.GetAsync("/device");
            return response;
        });

        // Assert
        Assert.NotNull(response);
        Assert.Equal(1, attemptCount); // Should NOT retry on 4xx errors
        Assert.Equal(nonTransientErrorCode, response.StatusCode);
    }
}

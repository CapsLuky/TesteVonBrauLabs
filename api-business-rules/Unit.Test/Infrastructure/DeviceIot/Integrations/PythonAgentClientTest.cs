using System.Net;
using System.Net.Http.Json;
using Core.Common;
using Core.DeviceIot.Models;
using FluentAssertions;
using Infrastruture.DeviceIot.Integrations;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Xunit;

namespace Unit.Test.Infrastructure.DeviceIot.Integrations;

/// <summary>
/// Testes de integração para PythonAgentClient.
/// Valida comunicação HTTP com Python Agent, execução de comandos e tratamento de erros.
/// </summary>
public class PythonAgentClientTest
{
    private readonly Mock<ILogger<PythonAgentClient>> _mockLogger;
    private readonly Mock<HttpMessageHandler> _mockHttpMessageHandler;
    private readonly HttpClient _httpClient;
    private readonly PythonAgentClient _sut;

    public PythonAgentClientTest()
    {
        _mockLogger = new Mock<ILogger<PythonAgentClient>>();
        _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        _httpClient = new HttpClient(_mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("http://localhost:8000")
        };
        
        _sut = new PythonAgentClient(_httpClient, _mockLogger.Object);
    }

    #region ExecuteCommandAsync Tests

    [Fact]
    public async Task ExecuteCommandAsync_WhenCommandExecutesSuccessfully_ShouldReturnSuccessResult()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string> { { "unit", "celsius" } };
        
        var expectedResult = new CommandExecutionResult
        {
            Success = true,
            Response = "25.5",
            Error = null
        };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedResult)
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri!.ToString().Contains("/execute")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Success.Should().BeTrue();
        result.Value.Response.Should().Be("25.5");
        result.Value.Error.Should().BeNull();
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenCommandFails_ShouldReturnFailureResult()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string> { { "unit", "celsius" } };
        
        var expectedResult = new CommandExecutionResult
        {
            Success = false,
            Response = "",
            Error = "Device not responding"
        };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedResult)
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Success.Should().BeFalse();
        result.Value.Error.Should().Be("Device not responding");
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenAgentReturns500_ShouldReturnAgentError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>();
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Internal Server Error")
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.AgentError);
        result.Errors.First().Message.Should().Contain("Erro ao executar comando");
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenAgentReturns400_ShouldReturnAgentError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "invalid_command";
        var parameters = new Dictionary<string, string>();
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("Invalid command")
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.AgentError);
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenNetworkError_ShouldReturnNetworkError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>();
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.NetworkError);
        result.Errors.First().Message.Should().Contain("Erro de comunicação com o Python Agent");
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenTimeout_ShouldReturnTimeoutError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>();
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new TaskCanceledException("Request timeout"));

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.Timeout);
        result.Errors.First().Message.Should().Contain("Timeout na comunicação com o Python Agent");
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenMultipleParameters_ShouldSendCorrectRequest()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "set_config";
        var parameters = new Dictionary<string, string>
        {
            { "param1", "value1" },
            { "param2", "value2" },
            { "param3", "value3" }
        };
        
        var expectedResult = new CommandExecutionResult
        {
            Success = true,
            Response = "Configuration updated",
            Error = null
        };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedResult)
        };
        
        HttpRequestMessage? capturedRequest = null;
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, ct) => capturedRequest = req)
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        
        capturedRequest.Should().NotBeNull();
        capturedRequest!.Method.Should().Be(HttpMethod.Post);
        capturedRequest.RequestUri!.ToString().Should().Contain("/execute");
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenEmptyParameters_ShouldSendRequestWithEmptyDictionary()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "reset";
        var parameters = new Dictionary<string, string>();
        
        var expectedResult = new CommandExecutionResult
        {
            Success = true,
            Response = "Device reset",
            Error = null
        };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedResult)
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value!.Success.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteCommandAsync_WhenAgentReturnsNullResponse_ShouldReturnAgentError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>();
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null")
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.AgentError);
        result.Errors.First().Message.Should().Contain("Resposta inválida do Python Agent");
    }

    #endregion
}

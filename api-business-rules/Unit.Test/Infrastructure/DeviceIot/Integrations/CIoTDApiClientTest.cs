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
/// Testes de integração para CIoTDApiClient.
/// Valida comunicação HTTP, tratamento de erros e resiliência.
/// </summary>
public class CIoTDApiClientTest
{
    private readonly Mock<ILogger<CIoTDApiClient>> _mockLogger;
    private readonly Mock<HttpMessageHandler> _mockHttpMessageHandler;
    private readonly HttpClient _httpClient;
    private readonly CIoTDApiClient _sut;

    public CIoTDApiClientTest()
    {
        _mockLogger = new Mock<ILogger<CIoTDApiClient>>();
        _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
        
        _httpClient = new HttpClient(_mockHttpMessageHandler.Object)
        {
            BaseAddress = new Uri("https://api.ciotd.example.com")
        };
        
        _sut = new CIoTDApiClient(_httpClient, _mockLogger.Object);
    }

    #region GetDevicesAsync Tests

    [Fact]
    public async Task GetDevicesAsync_WhenApiReturnsSuccess_ShouldReturnDeviceList()
    {
        // Arrange
        var expectedDeviceList = new DeviceList
        {
            Identifiers = new List<string> { "device-001", "device-002" }
        };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedDeviceList)
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains("/device")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifiers.Should().HaveCount(2);
        result.Value.Identifiers.Should().Contain("device-001");
    }

    [Fact]
    public async Task GetDevicesAsync_WhenApiReturnsEmptyList_ShouldReturnEmptyDeviceList()
    {
        // Arrange
        var emptyDeviceList = new DeviceList { Identifiers = new List<string>() };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(emptyDeviceList)
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value!.Identifiers.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDevicesAsync_WhenApiReturns500_ShouldReturnFailureResult()
    {
        // Arrange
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
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ApiError);
    }

    [Fact]
    public async Task GetDevicesAsync_WhenNetworkError_ShouldReturnNetworkErrorResult()
    {
        // Arrange
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.NetworkError);
        result.Errors.First().Message.Should().Contain("Erro de comunicação");
    }

    [Fact]
    public async Task GetDevicesAsync_WhenTimeout_ShouldReturnTimeoutErrorResult()
    {
        // Arrange
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new TaskCanceledException("Request timeout"));

        // Act
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.Timeout);
        result.Errors.First().Message.Should().Contain("Timeout");
    }

    #endregion

    #region GetDeviceByIdAsync Tests

    [Fact]
    public async Task GetDeviceByIdAsync_WhenDeviceExists_ShouldReturnDevice()
    {
        // Arrange
        var deviceId = "device-001";
        var expectedDevice = new Device
        {
            Identifier = deviceId,
            Description = "Test Device",
            Manufacturer = "Test Manufacturer",
            Url = "http://test.com",
            Commands = new List<CommandDescription>()
        };
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(expectedDevice)
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Get &&
                    req.RequestUri!.ToString().Contains($"/device/{deviceId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifier.Should().Be(deviceId);
        result.Value.Description.Should().Be("Test Device");
    }

    [Fact]
    public async Task GetDeviceByIdAsync_WhenDeviceNotFound_ShouldReturnDeviceNotFoundError()
    {
        // Arrange
        var deviceId = "non-existent-device";
        
        var responseMessage = new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("Device not found")
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.DeviceNotFound);
        result.Errors.First().Message.Should().Contain($"Dispositivo {deviceId} não encontrado");
    }

    [Fact]
    public async Task GetDeviceByIdAsync_WhenApiReturns500_ShouldReturnApiError()
    {
        // Arrange
        var deviceId = "device-001";
        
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
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ApiError);
    }

    [Fact]
    public async Task GetDeviceByIdAsync_WhenNetworkError_ShouldReturnNetworkError()
    {
        // Arrange
        var deviceId = "device-001";
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.NetworkError);
    }

    [Fact]
    public async Task GetDeviceByIdAsync_WhenTimeout_ShouldReturnTimeoutError()
    {
        // Arrange
        var deviceId = "device-001";
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new TaskCanceledException("Request timeout"));

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.Timeout);
    }

    #endregion

    #region HTTP Error Handling Tests

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task GetDevicesAsync_WhenApiReturns4xxError_ShouldReturnValidationError(HttpStatusCode statusCode)
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent("Client error")
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ValidationError);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task GetDevicesAsync_WhenApiReturns5xxError_ShouldReturnApiError(HttpStatusCode statusCode)
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent("Server error")
        };
        
        _mockHttpMessageHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        // Act
        var result = await _sut.GetDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ApiError);
    }

    #endregion
}

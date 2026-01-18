using Core.Common;
using Core.DeviceIot.Abstractions;
using Core.DeviceIot.Models;
using Core.DeviceIot.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Unit.Test.Core.DeviceIot;

/// <summary>
/// Testes unitários para DeviceService.
/// Valida lógica de negócio, validações e integração com Python Agent.
/// </summary>
public class DeviceServiceTest
{
    private readonly Mock<IPythonAgentClient> _mockPythonAgent;
    private readonly Mock<ILogger<DeviceService>> _mockLogger;
    private readonly DeviceService _sut; // System Under Test

    /// <summary>
    /// Inicializa uma nova instância da classe DeviceServiceTest.
    /// Configura os mocks necessários para os testes unitários.
    /// </summary>
    public DeviceServiceTest()
    {
        _mockPythonAgent = new Mock<IPythonAgentClient>();
        _mockLogger = new Mock<ILogger<DeviceService>>();
        
        _sut = new DeviceService(
            _mockPythonAgent.Object,
            _mockLogger.Object);
    }

    #region GetAllDevicesAsync Tests

    /// <summary>
    /// Testa se GetAllDevicesAsync retorna uma lista de dispositivos quando o Python Agent responde com sucesso.
    /// </summary>
    [Fact]
    public async Task GetAllDevicesAsync_WhenApiReturnsSuccess_ShouldReturnDeviceList()
    {
        // Arrange
        var expectedDeviceList = new DeviceList
        {
            Identifiers = new List<string> { "device-001", "device-002", "device-003" }
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<DeviceList>.Ok(expectedDeviceList));

        // Act
        var result = await _sut.GetAllDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifiers.Should().HaveCount(3);
        result.Value.Identifiers.Should().Contain("device-001");
        
        _mockPythonAgent.Verify(
            x => x.GetDevicesAsync(It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// Testa se GetAllDevicesAsync retorna um resultado de falha quando o Python Agent retorna erro.
    /// </summary>
    [Fact]
    public async Task GetAllDevicesAsync_WhenApiReturnsFailure_ShouldReturnFailureResult()
    {
        // Arrange
        var expectedError = new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação");
        
        _mockPythonAgent
            .Setup(x => x.GetDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<DeviceList>.Fail(new[] { expectedError }));

        // Act
        var result = await _sut.GetAllDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.NetworkError);
        result.Errors.First().Message.Should().Be("Erro de comunicação");
    }

    /// <summary>
    /// Testa se GetAllDevicesAsync retorna uma lista vazia quando o Python Agent não possui dispositivos cadastrados.
    /// </summary>
    [Fact]
    public async Task GetAllDevicesAsync_WhenApiReturnsEmptyList_ShouldReturnEmptyDeviceList()
    {
        // Arrange
        var emptyDeviceList = new DeviceList { Identifiers = new List<string>() };
        
        _mockPythonAgent
            .Setup(x => x.GetDevicesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<DeviceList>.Ok(emptyDeviceList));

        // Act
        var result = await _sut.GetAllDevicesAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifiers.Should().BeEmpty();
    }

    #endregion

    #region GetDeviceByIdAsync Tests

    /// <summary>
    /// Testa se GetDeviceByIdAsync retorna os detalhes do dispositivo quando ele existe no Python Agent.
    /// </summary>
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
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(expectedDevice));

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifier.Should().Be(deviceId);
        result.Value.Description.Should().Be("Test Device");
        result.Value.Manufacturer.Should().Be("Test Manufacturer");
        
        _mockPythonAgent.Verify(
            x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// Testa se GetDeviceByIdAsync retorna erro DEVICE_NOT_FOUND quando o dispositivo não existe.
    /// </summary>
    [Fact]
    public async Task GetDeviceByIdAsync_WhenDeviceNotFound_ShouldReturnFailureResult()
    {
        // Arrange
        var deviceId = "non-existent-device";
        var expectedError = new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {deviceId} não encontrado");
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Fail(new[] { expectedError }));

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.DeviceNotFound);
    }

    /// <summary>
    /// Testa se GetDeviceByIdAsync retorna erro NETWORK_ERROR quando ocorre falha de comunicação com o Python Agent.
    /// </summary>
    [Fact]
    public async Task GetDeviceByIdAsync_WhenNetworkError_ShouldReturnFailureResult()
    {
        // Arrange
        var deviceId = "device-001";
        var expectedError = new ErrorDetail(ErrorCodes.NetworkError, "Erro de comunicação com o Python Agent");
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Fail(new[] { expectedError }));

        // Act
        var result = await _sut.GetDeviceByIdAsync(deviceId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.NetworkError);
    }

    #endregion

    #region ExecuteCommandAsync Tests

    /// <summary>
    /// Testa se ExecuteCommandAsync executa o comando com sucesso quando todas as validações passam.
    /// </summary>
    [Fact]
    public async Task ExecuteCommandAsync_WhenAllValidationsPass_ShouldExecuteCommand()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string> { { "unit", "celsius" } };
        
        var device = new Device
        {
            Identifier = deviceId,
            Description = "Temperature Sensor",
            Manufacturer = "Test",
            Url = "http://test.com",
            Commands = new List<CommandDescription>
            {
                new CommandDescription
                {
                    Operation = commandName,
                    Description = "Read temperature",
                    Command = new Command
                    {
                        CommandString = "read_temp",
                        Parameters = new List<Parameter>
                        {
                            new Parameter { Name = "unit", Description = "Temperature unit" }
                        }
                    },
                    Result = "temperature value",
                    Format = "float"
                }
            }
        };
        
        var expectedResult = new CommandExecutionResult
        {
            Success = true,
            Response = "25.5",
            Error = null
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(device));
        
        _mockPythonAgent
            .Setup(x => x.ExecuteCommandAsync(deviceId, commandName, parameters, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<CommandExecutionResult>.Ok(expectedResult));

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Success.Should().BeTrue();
        result.Value.Response.Should().Be("25.5");
        
        _mockPythonAgent.Verify(
            x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()), 
            Times.Once);
        
        _mockPythonAgent.Verify(
            x => x.ExecuteCommandAsync(deviceId, commandName, parameters, It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// Testa se ExecuteCommandAsync retorna erro de validação quando o ID do dispositivo está vazio.
    /// </summary>
    [Fact]
    public async Task ExecuteCommandAsync_WhenDeviceIdIsEmpty_ShouldReturnValidationError()
    {
        // Arrange
        var deviceId = "";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>();

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ValidationError);
        result.Errors.First().Message.Should().Contain("Identificador do dispositivo é obrigatório");
        
        _mockPythonAgent.Verify(
            x => x.GetDeviceByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    /// <summary>
    /// Testa se ExecuteCommandAsync retorna erro de validação quando o nome do comando está vazio.
    /// </summary>
    [Fact]
    public async Task ExecuteCommandAsync_WhenCommandNameIsEmpty_ShouldReturnValidationError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "";
        var parameters = new Dictionary<string, string>();

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ValidationError);
        result.Errors.First().Message.Should().Contain("Nome do comando é obrigatório");
    }

    /// <summary>
    /// Testa se ExecuteCommandAsync retorna erro DEVICE_NOT_FOUND quando o dispositivo não existe.
    /// </summary>
    [Fact]
    public async Task ExecuteCommandAsync_WhenDeviceNotFound_ShouldReturnDeviceNotFoundError()
    {
        // Arrange
        var deviceId = "non-existent-device";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>();
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {deviceId} não encontrado") 
            }));

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.DeviceNotFound);
    }

    /// <summary>
    /// Testa se ExecuteCommandAsync retorna erro COMMAND_NOT_FOUND quando o comando não existe no dispositivo.
    /// </summary>
    [Fact]
    public async Task ExecuteCommandAsync_WhenCommandNotFound_ShouldReturnCommandNotFoundError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "non_existent_command";
        var parameters = new Dictionary<string, string>();
        
        var device = new Device
        {
            Identifier = deviceId,
            Description = "Test Device",
            Manufacturer = "Test",
            Url = "http://test.com",
            Commands = new List<CommandDescription>
            {
                new CommandDescription
                {
                    Operation = "read_temperature",
                    Description = "Read temperature",
                    Command = new Command { CommandString = "read_temp", Parameters = new List<Parameter>() },
                    Result = "temperature",
                    Format = "float"
                }
            }
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(device));

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.CommandNotFound);
        result.Errors.First().Message.Should().Contain($"Comando {commandName} não encontrado");
        
        _mockPythonAgent.Verify(
            x => x.ExecuteCommandAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    /// <summary>
    /// Testa se ExecuteCommandAsync retorna erro MISSING_PARAMETERS quando parâmetros obrigatórios estão ausentes.
    /// </summary>
    [Fact]
    public async Task ExecuteCommandAsync_WhenMissingRequiredParameters_ShouldReturnMissingParametersError()
    {
        // Arrange
        var deviceId = "device-001";
        var commandName = "read_temperature";
        var parameters = new Dictionary<string, string>(); // Missing "unit" parameter
        
        var device = new Device
        {
            Identifier = deviceId,
            Description = "Temperature Sensor",
            Manufacturer = "Test",
            Url = "http://test.com",
            Commands = new List<CommandDescription>
            {
                new CommandDescription
                {
                    Operation = commandName,
                    Description = "Read temperature",
                    Command = new Command
                    {
                        CommandString = "read_temp",
                        Parameters = new List<Parameter>
                        {
                            new Parameter { Name = "unit", Description = "Temperature unit" }
                        }
                    },
                    Result = "temperature value",
                    Format = "float"
                }
            }
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(device));

        // Act
        var result = await _sut.ExecuteCommandAsync(deviceId, commandName, parameters);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.MissingParameters);
        result.Errors.First().Message.Should().Contain("unit");
        
        _mockPythonAgent.Verify(
            x => x.ExecuteCommandAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    #endregion

    #region CreateDeviceAsync Tests

    /// <summary>
    /// Testa se CreateDeviceAsync cria um dispositivo com sucesso quando os dados são válidos.
    /// </summary>
    [Fact]
    public async Task CreateDeviceAsync_WhenDeviceIsValid_ShouldCreateDevice()
    {
        // Arrange
        var device = new Device
        {
            Identifier = "device-001",
            Description = "New Device",
            Manufacturer = "Test Manufacturer",
            Url = "http://test.com",
            Commands = new List<CommandDescription>()
        };
        
        _mockPythonAgent
            .Setup(x => x.CreateDeviceAsync(device, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(device));

        // Act
        var result = await _sut.CreateDeviceAsync(device);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifier.Should().Be("device-001");
        
        _mockPythonAgent.Verify(
            x => x.CreateDeviceAsync(device, It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// Testa se CreateDeviceAsync retorna erro de validação quando o identificador está vazio.
    /// </summary>
    [Fact]
    public async Task CreateDeviceAsync_WhenIdentifierIsEmpty_ShouldReturnValidationError()
    {
        // Arrange
        var device = new Device
        {
            Identifier = "",
            Description = "New Device",
            Manufacturer = "Test Manufacturer",
            Url = "http://test.com",
            Commands = new List<CommandDescription>()
        };

        // Act
        var result = await _sut.CreateDeviceAsync(device);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ValidationError);
        result.Errors.First().Message.Should().Contain("Identificador do dispositivo é obrigatório");
        
        _mockPythonAgent.Verify(
            x => x.CreateDeviceAsync(It.IsAny<Device>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    /// <summary>
    /// Testa se CreateDeviceAsync retorna erro de validação quando a descrição está vazia.
    /// </summary>
    [Fact]
    public async Task CreateDeviceAsync_WhenDescriptionIsEmpty_ShouldReturnValidationError()
    {
        // Arrange
        var device = new Device
        {
            Identifier = "device-001",
            Description = "",
            Manufacturer = "Test Manufacturer",
            Url = "http://test.com",
            Commands = new List<CommandDescription>()
        };

        // Act
        var result = await _sut.CreateDeviceAsync(device);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ValidationError);
        result.Errors.First().Message.Should().Contain("Descrição do dispositivo é obrigatória");
    }

    /// <summary>
    /// Testa se CreateDeviceAsync retorna erro de validação quando o fabricante está vazio.
    /// </summary>
    [Fact]
    public async Task CreateDeviceAsync_WhenManufacturerIsEmpty_ShouldReturnValidationError()
    {
        // Arrange
        var device = new Device
        {
            Identifier = "device-001",
            Description = "New Device",
            Manufacturer = "",
            Url = "http://test.com",
            Commands = new List<CommandDescription>()
        };

        // Act
        var result = await _sut.CreateDeviceAsync(device);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.ValidationError);
        result.Errors.First().Message.Should().Contain("Fabricante do dispositivo é obrigatório");
    }

    #endregion

    #region UpdateDeviceAsync Tests

    /// <summary>
    /// Testa se UpdateDeviceAsync atualiza um dispositivo com sucesso quando ele existe.
    /// </summary>
    [Fact]
    public async Task UpdateDeviceAsync_WhenDeviceExists_ShouldUpdateDevice()
    {
        // Arrange
        var deviceId = "device-001";
        var userId = "user-123";
        var existingDevice = new Device
        {
            Identifier = deviceId,
            Description = "Old Description",
            Manufacturer = "Old Manufacturer",
            Url = "http://old.com",
            Commands = new List<CommandDescription>()
        };
        
        var updatedDevice = new Device
        {
            Identifier = deviceId,
            Description = "New Description",
            Manufacturer = "New Manufacturer",
            Url = "http://new.com",
            Commands = new List<CommandDescription>()
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(existingDevice));
        
        _mockPythonAgent
            .Setup(x => x.UpdateDeviceAsync(deviceId, updatedDevice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(updatedDevice));

        // Act
        var result = await _sut.UpdateDeviceAsync(deviceId, updatedDevice, userId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Description.Should().Be("New Description");
        result.Value.Manufacturer.Should().Be("New Manufacturer");
        
        _mockPythonAgent.Verify(
            x => x.UpdateDeviceAsync(deviceId, updatedDevice, It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// Testa se UpdateDeviceAsync retorna erro DEVICE_NOT_FOUND quando o dispositivo não existe.
    /// </summary>
    [Fact]
    public async Task UpdateDeviceAsync_WhenDeviceNotFound_ShouldReturnFailureResult()
    {
        // Arrange
        var deviceId = "non-existent-device";
        var userId = "user-123";
        var device = new Device
        {
            Identifier = deviceId,
            Description = "New Description",
            Manufacturer = "New Manufacturer",
            Url = "http://new.com",
            Commands = new List<CommandDescription>()
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {deviceId} não encontrado") 
            }));

        // Act
        var result = await _sut.UpdateDeviceAsync(deviceId, device, userId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.DeviceNotFound);
        
        _mockPythonAgent.Verify(
            x => x.UpdateDeviceAsync(It.IsAny<string>(), It.IsAny<Device>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    #endregion

    #region DeleteDeviceAsync Tests

    /// <summary>
    /// Testa se DeleteDeviceAsync remove um dispositivo com sucesso quando ele existe.
    /// </summary>
    [Fact]
    public async Task DeleteDeviceAsync_WhenDeviceExists_ShouldDeleteDevice()
    {
        // Arrange
        var deviceId = "device-001";
        var userId = "user-123";
        var device = new Device
        {
            Identifier = deviceId,
            Description = "Device to Delete",
            Manufacturer = "Test",
            Url = "http://test.com",
            Commands = new List<CommandDescription>()
        };
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(device));
        
        _mockPythonAgent
            .Setup(x => x.DeleteDeviceAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Ok(device));

        // Act
        var result = await _sut.DeleteDeviceAsync(deviceId, userId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Identifier.Should().Be(deviceId);
        
        _mockPythonAgent.Verify(
            x => x.DeleteDeviceAsync(deviceId, It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// Testa se DeleteDeviceAsync retorna erro DEVICE_NOT_FOUND quando o dispositivo não existe.
    /// </summary>
    [Fact]
    public async Task DeleteDeviceAsync_WhenDeviceNotFound_ShouldReturnFailureResult()
    {
        // Arrange
        var deviceId = "non-existent-device";
        var userId = "user-123";
        
        _mockPythonAgent
            .Setup(x => x.GetDeviceByIdAsync(deviceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Device>.Fail(new[] { 
                new ErrorDetail(ErrorCodes.DeviceNotFound, $"Dispositivo {deviceId} não encontrado") 
            }));

        // Act
        var result = await _sut.DeleteDeviceAsync(deviceId, userId);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be(ErrorCodes.DeviceNotFound);
        
        _mockPythonAgent.Verify(
            x => x.DeleteDeviceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    #endregion
}
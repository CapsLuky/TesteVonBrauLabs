using Xunit;
using FluentAssertions;
using Core.Common;

namespace Unit.Test.Core.Common;

/// <summary>
/// Testes para a classe ErrorCodes.
/// </summary>
public class ErrorCodesTest
{
    #region Validation Error Codes Tests

    [Fact]
    public void ErrorCodes_ValidationError_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.ValidationError;

        // Assert
        code.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public void ErrorCodes_MissingParameters_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.MissingParameters;

        // Assert
        code.Should().Be("MISSING_PARAMETERS");
    }

    [Fact]
    public void ErrorCodes_InvalidParameter_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.InvalidParameter;

        // Assert
        code.Should().Be("INVALID_PARAMETER");
    }

    #endregion

    #region Resource Error Codes Tests

    [Fact]
    public void ErrorCodes_DeviceNotFound_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.DeviceNotFound;

        // Assert
        code.Should().Be("DEVICE_NOT_FOUND");
    }

    [Fact]
    public void ErrorCodes_CommandNotFound_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.CommandNotFound;

        // Assert
        code.Should().Be("COMMAND_NOT_FOUND");
    }

    [Fact]
    public void ErrorCodes_DeviceAlreadyExists_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.DeviceAlreadyExists;

        // Assert
        code.Should().Be("DEVICE_ALREADY_EXISTS");
    }

    #endregion

    #region Communication Error Codes Tests

    [Fact]
    public void ErrorCodes_NetworkError_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.NetworkError;

        // Assert
        code.Should().Be("NETWORK_ERROR");
    }

    [Fact]
    public void ErrorCodes_Timeout_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.Timeout;

        // Assert
        code.Should().Be("TIMEOUT");
    }

    [Fact]
    public void ErrorCodes_ApiError_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.ApiError;

        // Assert
        code.Should().Be("API_ERROR");
    }

    [Fact]
    public void ErrorCodes_AgentError_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.AgentError;

        // Assert
        code.Should().Be("AGENT_ERROR");
    }

    #endregion

    #region Authorization Error Codes Tests

    [Fact]
    public void ErrorCodes_Unauthorized_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.Unauthorized;

        // Assert
        code.Should().Be("UNAUTHORIZED");
    }

    [Fact]
    public void ErrorCodes_Forbidden_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.Forbidden;

        // Assert
        code.Should().Be("FORBIDDEN");
    }

    #endregion

    #region Internal Error Codes Tests

    [Fact]
    public void ErrorCodes_InternalError_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.InternalError;

        // Assert
        code.Should().Be("INTERNAL_ERROR");
    }

    [Fact]
    public void ErrorCodes_UnexpectedError_ShouldHaveCorrectValue()
    {
        // Arrange & Act
        var code = ErrorCodes.UnexpectedError;

        // Assert
        code.Should().Be("UNEXPECTED_ERROR");
    }

    #endregion

    #region Integration with ErrorDetail Tests

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_ValidationError_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(ErrorCodes.ValidationError, "Campo obrigatório");

        // Assert
        error.Code.Should().Be("VALIDATION_ERROR");
        error.Message.Should().Be("Campo obrigatório");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_DeviceNotFound_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.DeviceNotFound,
            "Dispositivo sensor-001 não encontrado",
            new Dictionary<string, string> { { "deviceId", "sensor-001" } }
        );

        // Assert
        error.Code.Should().Be("DEVICE_NOT_FOUND");
        error.Message.Should().Contain("sensor-001");
        error.Metadata.Should().ContainKey("deviceId");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_CommandNotFound_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.CommandNotFound,
            "Comando read_temperature não encontrado",
            new Dictionary<string, string>
            {
                { "deviceId", "sensor-001" },
                { "commandName", "read_temperature" }
            }
        );

        // Assert
        error.Code.Should().Be("COMMAND_NOT_FOUND");
        error.Message.Should().Contain("read_temperature");
        error.Metadata!["commandName"].Should().Be("read_temperature");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_MissingParameters_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.MissingParameters,
            "Parâmetros obrigatórios ausentes: sensor, unit",
            new Dictionary<string, string>
            {
                { "missingParams", "sensor, unit" },
                { "commandName", "read_sensor" }
            }
        );

        // Assert
        error.Code.Should().Be("MISSING_PARAMETERS");
        error.Message.Should().Contain("sensor, unit");
        error.Metadata!["missingParams"].Should().Be("sensor, unit");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_NetworkError_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.NetworkError,
            "Erro de comunicação com a API CIoTD",
            new Dictionary<string, string>
            {
                { "service", "CIoTDApi" },
                { "endpoint", "/device" }
            }
        );

        // Assert
        error.Code.Should().Be("NETWORK_ERROR");
        error.Message.Should().Contain("CIoTD");
        error.Metadata!["service"].Should().Be("CIoTDApi");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_Timeout_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.Timeout,
            "Timeout na comunicação com o Python Agent",
            new Dictionary<string, string>
            {
                { "service", "PythonAgent" },
                { "timeoutSeconds", "60" }
            }
        );

        // Assert
        error.Code.Should().Be("TIMEOUT");
        error.Message.Should().Contain("Timeout");
        error.Metadata!["service"].Should().Be("PythonAgent");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_AgentError_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.AgentError,
            "Erro ao executar comando no Python Agent",
            new Dictionary<string, string>
            {
                { "service", "PythonAgent" },
                { "operation", "execute_command" }
            }
        );

        // Assert
        error.Code.Should().Be("AGENT_ERROR");
        error.Message.Should().Contain("Python Agent");
        error.Metadata!["service"].Should().Be("PythonAgent");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_Unauthorized_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.Unauthorized,
            "Usuário não autenticado"
        );

        // Assert
        error.Code.Should().Be("UNAUTHORIZED");
        error.Message.Should().Be("Usuário não autenticado");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_Forbidden_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.Forbidden,
            "Usuário não tem permissão para acessar este recurso"
        );

        // Assert
        error.Code.Should().Be("FORBIDDEN");
        error.Message.Should().Contain("permissão");
    }

    [Fact]
    public void ErrorCodes_UsedWithErrorDetail_InternalError_ShouldWorkCorrectly()
    {
        // Arrange & Act
        var error = new ErrorDetail(
            ErrorCodes.InternalError,
            "Erro interno do servidor"
        );

        // Assert
        error.Code.Should().Be("INTERNAL_ERROR");
        error.Message.Should().Be("Erro interno do servidor");
    }

    #endregion

    #region Integration with Result<T> Tests

    [Fact]
    public void ErrorCodes_UsedInResultFail_WithDeviceNotFound_ShouldWorkCorrectly()
    {
        // Arrange
        var error = new ErrorDetail(ErrorCodes.DeviceNotFound, "Dispositivo não encontrado");
        var errors = new List<ErrorDetail> { error };

        // Act
        var result = Result<string>.Fail(errors);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be("DEVICE_NOT_FOUND");
    }

    [Fact]
    public void ErrorCodes_UsedInResultFail_WithMultipleErrors_ShouldWorkCorrectly()
    {
        // Arrange
        var error1 = new ErrorDetail(ErrorCodes.ValidationError, "Campo obrigatório");
        var error2 = new ErrorDetail(ErrorCodes.MissingParameters, "Parâmetros ausentes");
        var errors = new List<ErrorDetail> { error1, error2 };

        // Act
        var result = Result<string>.Fail(errors);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(2);
        result.Errors[0].Code.Should().Be("VALIDATION_ERROR");
        result.Errors[1].Code.Should().Be("MISSING_PARAMETERS");
    }

    [Fact]
    public void ErrorCodes_UsedInResultFail_WithCommunicationErrors_ShouldWorkCorrectly()
    {
        // Arrange
        var networkError = new ErrorDetail(ErrorCodes.NetworkError, "Erro de rede");
        var timeoutError = new ErrorDetail(ErrorCodes.Timeout, "Timeout");
        var errors = new List<ErrorDetail> { networkError, timeoutError };

        // Act
        var result = Result<string>.Fail(errors);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(2);
        result.Errors.Should().Contain(e => e.Code == "NETWORK_ERROR");
        result.Errors.Should().Contain(e => e.Code == "TIMEOUT");
    }

    #endregion

    #region Uniqueness Tests

    [Fact]
    public void ErrorCodes_AllValidationCodes_ShouldBeUnique()
    {
        // Arrange
        var validationCodes = new[]
        {
            ErrorCodes.ValidationError,
            ErrorCodes.MissingParameters,
            ErrorCodes.InvalidParameter
        };

        // Act & Assert
        validationCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ErrorCodes_AllResourceCodes_ShouldBeUnique()
    {
        // Arrange
        var resourceCodes = new[]
        {
            ErrorCodes.DeviceNotFound,
            ErrorCodes.CommandNotFound,
            ErrorCodes.DeviceAlreadyExists
        };

        // Act & Assert
        resourceCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ErrorCodes_AllCommunicationCodes_ShouldBeUnique()
    {
        // Arrange
        var communicationCodes = new[]
        {
            ErrorCodes.NetworkError,
            ErrorCodes.Timeout,
            ErrorCodes.ApiError,
            ErrorCodes.AgentError
        };

        // Act & Assert
        communicationCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ErrorCodes_AllAuthorizationCodes_ShouldBeUnique()
    {
        // Arrange
        var authorizationCodes = new[]
        {
            ErrorCodes.Unauthorized,
            ErrorCodes.Forbidden
        };

        // Act & Assert
        authorizationCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ErrorCodes_AllInternalCodes_ShouldBeUnique()
    {
        // Arrange
        var internalCodes = new[]
        {
            ErrorCodes.InternalError,
            ErrorCodes.UnexpectedError
        };

        // Act & Assert
        internalCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void ErrorCodes_AllCodes_ShouldBeUnique()
    {
        // Arrange
        var allCodes = new[]
        {
            // Validation
            ErrorCodes.ValidationError,
            ErrorCodes.MissingParameters,
            ErrorCodes.InvalidParameter,
            // Resource
            ErrorCodes.DeviceNotFound,
            ErrorCodes.CommandNotFound,
            ErrorCodes.DeviceAlreadyExists,
            // Communication
            ErrorCodes.NetworkError,
            ErrorCodes.Timeout,
            ErrorCodes.ApiError,
            ErrorCodes.AgentError,
            // Authorization
            ErrorCodes.Unauthorized,
            ErrorCodes.Forbidden,
            // Internal
            ErrorCodes.InternalError,
            ErrorCodes.UnexpectedError
        };

        // Act & Assert
        allCodes.Should().OnlyHaveUniqueItems();
        allCodes.Should().HaveCount(14);
    }

    #endregion

    #region Format Tests

    [Fact]
    public void ErrorCodes_AllCodes_ShouldBeUppercaseWithUnderscores()
    {
        // Arrange
        var allCodes = new[]
        {
            ErrorCodes.ValidationError,
            ErrorCodes.MissingParameters,
            ErrorCodes.InvalidParameter,
            ErrorCodes.DeviceNotFound,
            ErrorCodes.CommandNotFound,
            ErrorCodes.DeviceAlreadyExists,
            ErrorCodes.NetworkError,
            ErrorCodes.Timeout,
            ErrorCodes.ApiError,
            ErrorCodes.AgentError,
            ErrorCodes.Unauthorized,
            ErrorCodes.Forbidden,
            ErrorCodes.InternalError,
            ErrorCodes.UnexpectedError
        };

        // Act & Assert
        foreach (var code in allCodes)
        {
            code.Should().MatchRegex("^[A-Z_]+$", $"código {code} deve conter apenas letras maiúsculas e underscores");
        }
    }

    [Fact]
    public void ErrorCodes_AllCodes_ShouldNotBeNullOrEmpty()
    {
        // Arrange
        var allCodes = new[]
        {
            ErrorCodes.ValidationError,
            ErrorCodes.MissingParameters,
            ErrorCodes.InvalidParameter,
            ErrorCodes.DeviceNotFound,
            ErrorCodes.CommandNotFound,
            ErrorCodes.DeviceAlreadyExists,
            ErrorCodes.NetworkError,
            ErrorCodes.Timeout,
            ErrorCodes.ApiError,
            ErrorCodes.AgentError,
            ErrorCodes.Unauthorized,
            ErrorCodes.Forbidden,
            ErrorCodes.InternalError,
            ErrorCodes.UnexpectedError
        };

        // Act & Assert
        foreach (var code in allCodes)
        {
            code.Should().NotBeNullOrEmpty();
        }
    }

    #endregion
}

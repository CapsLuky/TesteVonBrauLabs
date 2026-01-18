using Xunit;
using FluentAssertions;
using Core.Common;

namespace Unit.Test.Core.Common;

/// <summary>
/// Testes para a classe ErrorDetail.
/// </summary>
public class ErrorDetailTest
{
    #region Constructor Tests

    [Fact]
    public void ErrorDetail_Constructor_WithCodeAndMessage_ShouldSetPropertiesCorrectly()
    {
        // Arrange
        var code = "VALIDATION_ERROR";
        var message = "O campo é obrigatório";

        // Act
        var error = new ErrorDetail(code, message);

        // Assert
        error.Code.Should().Be(code);
        error.Message.Should().Be(message);
        error.Metadata.Should().BeNull();
    }

    [Fact]
    public void ErrorDetail_Constructor_WithCodeMessageAndMetadata_ShouldSetAllPropertiesCorrectly()
    {
        // Arrange
        var code = "DEVICE_NOT_FOUND";
        var message = "Dispositivo não encontrado";
        var metadata = new Dictionary<string, string>
        {
            { "deviceId", "sensor-001" },
            { "timestamp", "2024-01-15T10:30:00Z" }
        };

        // Act
        var error = new ErrorDetail(code, message, metadata);

        // Assert
        error.Code.Should().Be(code);
        error.Message.Should().Be(message);
        error.Metadata.Should().NotBeNull();
        error.Metadata.Should().HaveCount(2);
        error.Metadata!["deviceId"].Should().Be("sensor-001");
        error.Metadata["timestamp"].Should().Be("2024-01-15T10:30:00Z");
    }

    [Fact]
    public void ErrorDetail_Constructor_WithNullMetadata_ShouldSetMetadataToNull()
    {
        // Arrange
        var code = "TIMEOUT";
        var message = "Timeout na comunicação";

        // Act
        var error = new ErrorDetail(code, message, null);

        // Assert
        error.Code.Should().Be(code);
        error.Message.Should().Be(message);
        error.Metadata.Should().BeNull();
    }

    [Fact]
    public void ErrorDetail_Constructor_WithEmptyMetadata_ShouldSetEmptyDictionary()
    {
        // Arrange
        var code = "NETWORK_ERROR";
        var message = "Erro de rede";
        var metadata = new Dictionary<string, string>();

        // Act
        var error = new ErrorDetail(code, message, metadata);

        // Assert
        error.Code.Should().Be(code);
        error.Message.Should().Be(message);
        error.Metadata.Should().NotBeNull();
        error.Metadata.Should().BeEmpty();
    }

    #endregion

    #region Record Behavior Tests

    [Fact]
    public void ErrorDetail_WithExpression_ShouldCreateNewInstanceWithModifiedProperty()
    {
        // Arrange
        var original = new ErrorDetail("ERROR_001", "Erro original");

        // Act
        var modified = original with { Message = "Erro modificado" };

        // Assert
        modified.Code.Should().Be(original.Code);
        modified.Message.Should().Be("Erro modificado");
        original.Message.Should().Be("Erro original"); // Original não foi modificado
    }

    [Fact]
    public void ErrorDetail_Equality_ShouldCompareByValue()
    {
        // Arrange
        var error1 = new ErrorDetail("ERROR_001", "Mensagem de erro");
        var error2 = new ErrorDetail("ERROR_001", "Mensagem de erro");
        var error3 = new ErrorDetail("ERROR_002", "Mensagem de erro");

        // Act & Assert
        error1.Should().Be(error2); // Mesmos valores
        error1.Should().NotBe(error3); // Código diferente
    }

    [Fact]
    public void ErrorDetail_Equality_WithMetadata_ShouldCompareByReference()
    {
        // Arrange
        var metadata1 = new Dictionary<string, string> { { "key", "value" } };
        var metadata2 = new Dictionary<string, string> { { "key", "value" } };

        var error1 = new ErrorDetail("ERROR_001", "Mensagem", metadata1);
        var error2 = new ErrorDetail("ERROR_001", "Mensagem", metadata1); // Mesma referência
        var error3 = new ErrorDetail("ERROR_001", "Mensagem", metadata2); // Referência diferente

        // Act & Assert
        error1.Should().Be(error2); // Mesma referência de metadata
        error1.Should().NotBe(error3); // Referência diferente de metadata (mesmo conteúdo)
    }

    [Fact]
    public void ErrorDetail_GetHashCode_ShouldBeConsistent()
    {
        // Arrange
        var error1 = new ErrorDetail("ERROR_001", "Mensagem");
        var error2 = new ErrorDetail("ERROR_001", "Mensagem");

        // Act & Assert
        error1.GetHashCode().Should().Be(error2.GetHashCode());
    }

    #endregion

    #region Common Error Scenarios Tests

    [Fact]
    public void ErrorDetail_DeviceNotFoundError_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Simular erro de dispositivo não encontrado
        var error = new ErrorDetail(
            "DEVICE_NOT_FOUND",
            "Dispositivo sensor-001 não encontrado",
            new Dictionary<string, string> { { "deviceId", "sensor-001" } }
        );

        // Assert
        error.Code.Should().Be("DEVICE_NOT_FOUND");
        error.Message.Should().Contain("sensor-001");
        error.Metadata.Should().ContainKey("deviceId");
    }

    [Fact]
    public void ErrorDetail_ValidationError_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Simular erro de validação
        var error = new ErrorDetail(
            "VALIDATION_ERROR",
            "O campo 'description' é obrigatório",
            new Dictionary<string, string>
            {
                { "field", "description" },
                { "rule", "required" }
            }
        );

        // Assert
        error.Code.Should().Be("VALIDATION_ERROR");
        error.Message.Should().Contain("description");
        error.Metadata!["field"].Should().Be("description");
        error.Metadata["rule"].Should().Be("required");
    }

    [Fact]
    public void ErrorDetail_NetworkError_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Simular erro de rede
        var error = new ErrorDetail(
            "NETWORK_ERROR",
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
        error.Metadata["endpoint"].Should().Be("/device");
    }

    [Fact]
    public void ErrorDetail_TimeoutError_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Simular erro de timeout
        var error = new ErrorDetail(
            "TIMEOUT",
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
        error.Metadata["timeoutSeconds"].Should().Be("60");
    }

    [Fact]
    public void ErrorDetail_CommandNotFoundError_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Simular erro de comando não encontrado
        var error = new ErrorDetail(
            "COMMAND_NOT_FOUND",
            "Comando 'read_temperature' não encontrado no dispositivo",
            new Dictionary<string, string>
            {
                { "deviceId", "sensor-001" },
                { "commandName", "read_temperature" }
            }
        );

        // Assert
        error.Code.Should().Be("COMMAND_NOT_FOUND");
        error.Message.Should().Contain("read_temperature");
        error.Metadata!["deviceId"].Should().Be("sensor-001");
        error.Metadata["commandName"].Should().Be("read_temperature");
    }

    [Fact]
    public void ErrorDetail_MissingParametersError_ShouldBeCreatedCorrectly()
    {
        // Arrange & Act - Simular erro de parâmetros faltando
        var error = new ErrorDetail(
            "MISSING_PARAMETERS",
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
        error.Metadata["commandName"].Should().Be("read_sensor");
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public void ErrorDetail_WithEmptyCode_ShouldStillBeCreated()
    {
        // Arrange & Act
        var error = new ErrorDetail("", "Mensagem de erro");

        // Assert
        error.Code.Should().BeEmpty();
        error.Message.Should().Be("Mensagem de erro");
    }

    [Fact]
    public void ErrorDetail_WithEmptyMessage_ShouldStillBeCreated()
    {
        // Arrange & Act
        var error = new ErrorDetail("ERROR_001", "");

        // Assert
        error.Code.Should().Be("ERROR_001");
        error.Message.Should().BeEmpty();
    }

    [Fact]
    public void ErrorDetail_WithLongMessage_ShouldHandleCorrectly()
    {
        // Arrange
        var longMessage = new string('A', 1000);

        // Act
        var error = new ErrorDetail("ERROR_001", longMessage);

        // Assert
        error.Message.Should().HaveLength(1000);
        error.Message.Should().Be(longMessage);
    }

    [Fact]
    public void ErrorDetail_WithSpecialCharactersInMessage_ShouldHandleCorrectly()
    {
        // Arrange
        var message = "Erro: <tag> & \"quotes\" 'apostrophe' \n\r\t";

        // Act
        var error = new ErrorDetail("ERROR_001", message);

        // Assert
        error.Message.Should().Be(message);
    }

    [Fact]
    public void ErrorDetail_WithMultipleMetadataEntries_ShouldHandleCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, string>
        {
            { "key1", "value1" },
            { "key2", "value2" },
            { "key3", "value3" },
            { "key4", "value4" },
            { "key5", "value5" }
        };

        // Act
        var error = new ErrorDetail("ERROR_001", "Mensagem", metadata);

        // Assert
        error.Metadata.Should().HaveCount(5);
        error.Metadata.Should().ContainKeys("key1", "key2", "key3", "key4", "key5");
    }

    #endregion

    #region Integration with Result<T> Tests

    [Fact]
    public void ErrorDetail_UsedInResultFail_ShouldWorkCorrectly()
    {
        // Arrange
        var error = new ErrorDetail("ERROR_001", "Erro de teste");
        var errors = new List<ErrorDetail> { error };

        // Act
        var result = Result<string>.Fail(errors);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors.First().Code.Should().Be("ERROR_001");
        result.Errors.First().Message.Should().Be("Erro de teste");
    }

    [Fact]
    public void ErrorDetail_MultipleErrorsInResult_ShouldWorkCorrectly()
    {
        // Arrange
        var error1 = new ErrorDetail("ERROR_001", "Primeiro erro");
        var error2 = new ErrorDetail("ERROR_002", "Segundo erro");
        var errors = new List<ErrorDetail> { error1, error2 };

        // Act
        var result = Result<string>.Fail(errors);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().HaveCount(2);
        result.Errors[0].Code.Should().Be("ERROR_001");
        result.Errors[1].Code.Should().Be("ERROR_002");
    }

    #endregion
}

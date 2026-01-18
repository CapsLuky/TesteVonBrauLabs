using Xunit;
using FluentAssertions;
using Core.Generic.Model;

namespace Unit.Test.Core.Generic;

/// <summary>
/// Testes para os modelos de configuração de serviços externos.
/// </summary>
public class ExternalServicesConfigurationTest
{
    #region ExternalServicesConfiguration Tests

    [Fact]
    public void ExternalServicesConfiguration_DefaultConstructor_ShouldInitializeWithDefaultValues()
    {
        // Arrange & Act
        var config = new ExternalServicesConfiguration();

        // Assert
        config.Should().NotBeNull();
        config.CIoTDApi.Should().NotBeNull();
        config.PythonAgent.Should().NotBeNull();
    }

    [Fact]
    public void ExternalServicesConfiguration_WithInitializer_ShouldSetPropertiesCorrectly()
    {
        // Arrange
        var ciotdConfig = new CIoTDApiConfiguration
        {
            BaseUrl = "https://api.ciotd.example.com",
            Timeout = 45
        };

        var pythonAgentConfig = new PythonAgentConfiguration
        {
            BaseUrl = "http://localhost:8000",
            Timeout = 90
        };

        // Act
        var config = new ExternalServicesConfiguration
        {
            CIoTDApi = ciotdConfig,
            PythonAgent = pythonAgentConfig
        };

        // Assert
        config.CIoTDApi.Should().Be(ciotdConfig);
        config.PythonAgent.Should().Be(pythonAgentConfig);
    }

    [Fact]
    public void ExternalServicesConfiguration_WithExpression_ShouldCreateNewInstanceWithModifiedProperty()
    {
        // Arrange
        var original = new ExternalServicesConfiguration();
        var newCiotdConfig = new CIoTDApiConfiguration
        {
            BaseUrl = "https://new-api.example.com",
            Timeout = 60
        };

        // Act
        var modified = original with { CIoTDApi = newCiotdConfig };

        // Assert
        modified.CIoTDApi.Should().Be(newCiotdConfig);
        modified.PythonAgent.Should().Be(original.PythonAgent);
        original.CIoTDApi.Should().NotBe(newCiotdConfig); // Original não foi modificado
    }

    #endregion

    #region CIoTDApiConfiguration Tests

    [Fact]
    public void CIoTDApiConfiguration_DefaultConstructor_ShouldHaveDefaultTimeout()
    {
        // Arrange & Act
        var config = new CIoTDApiConfiguration();

        // Assert
        config.BaseUrl.Should().BeEmpty();
        config.Timeout.Should().Be(30); // Valor padrão conforme especificação
    }

    [Fact]
    public void CIoTDApiConfiguration_WithInitializer_ShouldSetPropertiesCorrectly()
    {
        // Arrange
        var baseUrl = "https://api.ciotd.example.com";
        var timeout = 45;

        // Act
        var config = new CIoTDApiConfiguration
        {
            BaseUrl = baseUrl,
            Timeout = timeout
        };

        // Assert
        config.BaseUrl.Should().Be(baseUrl);
        config.Timeout.Should().Be(timeout);
    }

    [Fact]
    public void CIoTDApiConfiguration_WithExpression_ShouldCreateNewInstanceWithModifiedProperty()
    {
        // Arrange
        var original = new CIoTDApiConfiguration
        {
            BaseUrl = "https://original.example.com",
            Timeout = 30
        };

        // Act
        var modified = original with { Timeout = 60 };

        // Assert
        modified.BaseUrl.Should().Be(original.BaseUrl);
        modified.Timeout.Should().Be(60);
        original.Timeout.Should().Be(30); // Original não foi modificado
    }

    [Fact]
    public void CIoTDApiConfiguration_Equality_ShouldCompareByValue()
    {
        // Arrange
        var config1 = new CIoTDApiConfiguration
        {
            BaseUrl = "https://api.example.com",
            Timeout = 30
        };

        var config2 = new CIoTDApiConfiguration
        {
            BaseUrl = "https://api.example.com",
            Timeout = 30
        };

        var config3 = new CIoTDApiConfiguration
        {
            BaseUrl = "https://api.example.com",
            Timeout = 60
        };

        // Act & Assert
        config1.Should().Be(config2); // Mesmos valores
        config1.Should().NotBe(config3); // Timeout diferente
    }

    #endregion

    #region PythonAgentConfiguration Tests

    [Fact]
    public void PythonAgentConfiguration_DefaultConstructor_ShouldHaveDefaultTimeout()
    {
        // Arrange & Act
        var config = new PythonAgentConfiguration();

        // Assert
        config.BaseUrl.Should().BeEmpty();
        config.Timeout.Should().Be(60); // Valor padrão maior devido à comunicação Telnet
    }

    [Fact]
    public void PythonAgentConfiguration_WithInitializer_ShouldSetPropertiesCorrectly()
    {
        // Arrange
        var baseUrl = "http://localhost:8000";
        var timeout = 90;

        // Act
        var config = new PythonAgentConfiguration
        {
            BaseUrl = baseUrl,
            Timeout = timeout
        };

        // Assert
        config.BaseUrl.Should().Be(baseUrl);
        config.Timeout.Should().Be(timeout);
    }

    [Fact]
    public void PythonAgentConfiguration_WithExpression_ShouldCreateNewInstanceWithModifiedProperty()
    {
        // Arrange
        var original = new PythonAgentConfiguration
        {
            BaseUrl = "http://localhost:8000",
            Timeout = 60
        };

        // Act
        var modified = original with { BaseUrl = "http://localhost:9000" };

        // Assert
        modified.BaseUrl.Should().Be("http://localhost:9000");
        modified.Timeout.Should().Be(original.Timeout);
        original.BaseUrl.Should().Be("http://localhost:8000"); // Original não foi modificado
    }

    [Fact]
    public void PythonAgentConfiguration_Equality_ShouldCompareByValue()
    {
        // Arrange
        var config1 = new PythonAgentConfiguration
        {
            BaseUrl = "http://localhost:8000",
            Timeout = 60
        };

        var config2 = new PythonAgentConfiguration
        {
            BaseUrl = "http://localhost:8000",
            Timeout = 60
        };

        var config3 = new PythonAgentConfiguration
        {
            BaseUrl = "http://localhost:9000",
            Timeout = 60
        };

        // Act & Assert
        config1.Should().Be(config2); // Mesmos valores
        config1.Should().NotBe(config3); // BaseUrl diferente
    }

    #endregion

    #region HttpClientConfiguration Tests

    [Fact]
    public void HttpClientConfiguration_DefaultConstructor_ShouldHaveDefaultValues()
    {
        // Arrange & Act
        var config = new HttpClientConfiguration();

        // Assert
        config.RetryCount.Should().Be(3); // Valor padrão conforme especificação
        config.RetryDelaySeconds.Should().Be(2); // Valor padrão conforme especificação
    }

    [Fact]
    public void HttpClientConfiguration_WithInitializer_ShouldSetPropertiesCorrectly()
    {
        // Arrange
        var retryCount = 5;
        var retryDelaySeconds = 3;

        // Act
        var config = new HttpClientConfiguration
        {
            RetryCount = retryCount,
            RetryDelaySeconds = retryDelaySeconds
        };

        // Assert
        config.RetryCount.Should().Be(retryCount);
        config.RetryDelaySeconds.Should().Be(retryDelaySeconds);
    }

    [Fact]
    public void HttpClientConfiguration_WithExpression_ShouldCreateNewInstanceWithModifiedProperty()
    {
        // Arrange
        var original = new HttpClientConfiguration
        {
            RetryCount = 3,
            RetryDelaySeconds = 2
        };

        // Act
        var modified = original with { RetryCount = 5 };

        // Assert
        modified.RetryCount.Should().Be(5);
        modified.RetryDelaySeconds.Should().Be(original.RetryDelaySeconds);
        original.RetryCount.Should().Be(3); // Original não foi modificado
    }

    [Fact]
    public void HttpClientConfiguration_Equality_ShouldCompareByValue()
    {
        // Arrange
        var config1 = new HttpClientConfiguration
        {
            RetryCount = 3,
            RetryDelaySeconds = 2
        };

        var config2 = new HttpClientConfiguration
        {
            RetryCount = 3,
            RetryDelaySeconds = 2
        };

        var config3 = new HttpClientConfiguration
        {
            RetryCount = 5,
            RetryDelaySeconds = 2
        };

        // Act & Assert
        config1.Should().Be(config2); // Mesmos valores
        config1.Should().NotBe(config3); // RetryCount diferente
    }

    [Fact]
    public void HttpClientConfiguration_DefaultValues_ShouldMatchSpecification()
    {
        // Arrange & Act
        var config = new HttpClientConfiguration();

        // Assert - Validar valores padrão conforme Requisito 8
        config.RetryCount.Should().Be(3, "porque a especificação define 3 tentativas de retry");
        config.RetryDelaySeconds.Should().Be(2, "porque a especificação define 2 segundos de delay base");
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void ExternalServicesConfiguration_CompleteConfiguration_ShouldWorkCorrectly()
    {
        // Arrange & Act - Simular configuração completa como seria carregada do appsettings.json
        var config = new ExternalServicesConfiguration
        {
            CIoTDApi = new CIoTDApiConfiguration
            {
                BaseUrl = "https://api.ciotd.example.com",
                Timeout = 30
            },
            PythonAgent = new PythonAgentConfiguration
            {
                BaseUrl = "http://localhost:8000",
                Timeout = 60
            }
        };

        // Assert
        config.CIoTDApi.BaseUrl.Should().Be("https://api.ciotd.example.com");
        config.CIoTDApi.Timeout.Should().Be(30);
        config.PythonAgent.BaseUrl.Should().Be("http://localhost:8000");
        config.PythonAgent.Timeout.Should().Be(60);
    }

    [Fact]
    public void AllConfigurations_ShouldBeImmutable()
    {
        // Arrange
        var externalServices = new ExternalServicesConfiguration();
        var ciotdApi = new CIoTDApiConfiguration();
        var pythonAgent = new PythonAgentConfiguration();
        var httpClient = new HttpClientConfiguration();

        // Act - Tentar modificar usando 'with' expression
        var modifiedExternal = externalServices with { };
        var modifiedCiotd = ciotdApi with { };
        var modifiedPython = pythonAgent with { };
        var modifiedHttp = httpClient with { };

        // Assert - Records são imutáveis por natureza
        modifiedExternal.Should().Be(externalServices);
        modifiedCiotd.Should().Be(ciotdApi);
        modifiedPython.Should().Be(pythonAgent);
        modifiedHttp.Should().Be(httpClient);
    }

    #endregion
}

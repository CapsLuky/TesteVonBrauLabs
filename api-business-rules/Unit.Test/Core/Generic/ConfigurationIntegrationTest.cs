using Xunit;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Core.Generic.Model;

namespace Unit.Test.Core.Generic;

/// <summary>
/// Testes de integração para validar o carregamento de configurações do appsettings.json.
/// </summary>
public class ConfigurationIntegrationTest
{
    #region Configuration Loading Tests

    [Fact]
    public void AppsettingsJson_ShouldLoadExternalServicesConfiguration()
    {
        // Arrange - Criar configuração simulando o appsettings.json
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["ExternalServices:CIoTDApi:BaseUrl"] = "https://api.ciotd.example.com",
            ["ExternalServices:CIoTDApi:Timeout"] = "30",
            ["ExternalServices:PythonAgent:BaseUrl"] = "http://localhost:8000",
            ["ExternalServices:PythonAgent:Timeout"] = "60"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        // Act - Fazer bind da configuração para o modelo
        var externalServices = new ExternalServicesConfiguration();
        configuration.GetSection("ExternalServices").Bind(externalServices);

        // Assert
        externalServices.Should().NotBeNull();
        externalServices.CIoTDApi.BaseUrl.Should().Be("https://api.ciotd.example.com");
        externalServices.CIoTDApi.Timeout.Should().Be(30);
        externalServices.PythonAgent.BaseUrl.Should().Be("http://localhost:8000");
        externalServices.PythonAgent.Timeout.Should().Be(60);
    }

    [Fact]
    public void AppsettingsJson_ShouldLoadHttpClientConfiguration()
    {
        // Arrange - Criar configuração simulando o appsettings.json
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["HttpClient:RetryCount"] = "3",
            ["HttpClient:RetryDelaySeconds"] = "2"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        // Act - Fazer bind da configuração para o modelo
        var httpClientConfig = new HttpClientConfiguration();
        configuration.GetSection("HttpClient").Bind(httpClientConfig);

        // Assert
        httpClientConfig.Should().NotBeNull();
        httpClientConfig.RetryCount.Should().Be(3);
        httpClientConfig.RetryDelaySeconds.Should().Be(2);
    }

    [Fact]
    public void AppsettingsJson_WithMissingValues_ShouldUseDefaultValues()
    {
        // Arrange - Criar configuração vazia
        var inMemorySettings = new Dictionary<string, string?>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        // Act - Fazer bind da configuração para o modelo
        var externalServices = new ExternalServicesConfiguration();
        configuration.GetSection("ExternalServices").Bind(externalServices);

        var httpClientConfig = new HttpClientConfiguration();
        configuration.GetSection("HttpClient").Bind(httpClientConfig);

        // Assert - Deve usar valores padrão dos modelos
        externalServices.CIoTDApi.Timeout.Should().Be(30);
        externalServices.PythonAgent.Timeout.Should().Be(60);
        httpClientConfig.RetryCount.Should().Be(3);
        httpClientConfig.RetryDelaySeconds.Should().Be(2);
    }

    [Fact]
    public void AppsettingsJson_CompleteConfiguration_ShouldLoadAllSettings()
    {
        // Arrange - Criar configuração completa simulando o appsettings.json
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["Logging:LogLevel:Default"] = "Information",
            ["Logging:LogLevel:Microsoft.AspNetCore"] = "Warning",
            ["Logging:LogLevel:System.Net.Http.HttpClient"] = "Warning",
            ["AllowedHosts"] = "*",
            ["Authentication:Username"] = "admin",
            ["Authentication:Password"] = "fixture-pass",
            ["ExternalServices:CIoTDApi:BaseUrl"] = "https://api.ciotd.example.com",
            ["ExternalServices:CIoTDApi:Timeout"] = "30",
            ["ExternalServices:PythonAgent:BaseUrl"] = "http://localhost:8000",
            ["ExternalServices:PythonAgent:Timeout"] = "60",
            ["HttpClient:RetryCount"] = "3",
            ["HttpClient:RetryDelaySeconds"] = "2"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        // Act - Fazer bind das configurações
        var externalServices = new ExternalServicesConfiguration();
        configuration.GetSection("ExternalServices").Bind(externalServices);

        var httpClientConfig = new HttpClientConfiguration();
        configuration.GetSection("HttpClient").Bind(httpClientConfig);

        // Assert - Validar todas as configurações
        externalServices.CIoTDApi.BaseUrl.Should().Be("https://api.ciotd.example.com");
        externalServices.CIoTDApi.Timeout.Should().Be(30);
        externalServices.PythonAgent.BaseUrl.Should().Be("http://localhost:8000");
        externalServices.PythonAgent.Timeout.Should().Be(60);
        httpClientConfig.RetryCount.Should().Be(3);
        httpClientConfig.RetryDelaySeconds.Should().Be(2);
    }

    [Fact]
    public void AppsettingsJson_GetMethod_ShouldLoadConfigurationCorrectly()
    {
        // Arrange - Criar configuração simulando o appsettings.json
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["ExternalServices:CIoTDApi:BaseUrl"] = "https://api.ciotd.example.com",
            ["ExternalServices:CIoTDApi:Timeout"] = "30",
            ["ExternalServices:PythonAgent:BaseUrl"] = "http://localhost:8000",
            ["ExternalServices:PythonAgent:Timeout"] = "60",
            ["HttpClient:RetryCount"] = "3",
            ["HttpClient:RetryDelaySeconds"] = "2"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        // Act - Usar o método Get<T>() para carregar a configuração
        var externalServices = configuration
            .GetSection("ExternalServices")
            .Get<ExternalServicesConfiguration>();

        var httpClientConfig = configuration
            .GetSection("HttpClient")
            .Get<HttpClientConfiguration>();

        // Assert
        externalServices.Should().NotBeNull();
        externalServices!.CIoTDApi.BaseUrl.Should().Be("https://api.ciotd.example.com");
        externalServices.CIoTDApi.Timeout.Should().Be(30);
        externalServices.PythonAgent.BaseUrl.Should().Be("http://localhost:8000");
        externalServices.PythonAgent.Timeout.Should().Be(60);

        httpClientConfig.Should().NotBeNull();
        httpClientConfig!.RetryCount.Should().Be(3);
        httpClientConfig.RetryDelaySeconds.Should().Be(2);
    }

    #endregion
}

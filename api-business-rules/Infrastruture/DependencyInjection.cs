using Core.DeviceIot.Abstractions;
using Core.Generic.Model;
using Infrastruture.DeviceIot.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace Infrastruture;

/// <summary>
/// Classe de extensão para configuração de injeção de dependências da camada de Infraestrutura.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adiciona os serviços da camada de Infraestrutura ao contêiner de injeção de dependências.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <param name="configuration">Configuração da aplicação.</param>
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddExternalServices(configuration);
    }
    
    /// <summary>
    /// Registra os serviços de integração com APIs externas e repositórios.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <param name="configuration">Configuração da aplicação.</param>
    /// <returns>A coleção de serviços atualizada.</returns>
    private static IServiceCollection AddExternalServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configurar opções
        services.Configure<ExternalServicesConfiguration>(
            configuration.GetSection("ExternalServices"));
        services.Configure<HttpClientConfiguration>(
            configuration.GetSection("HttpClient"));

        var externalServices = configuration
            .GetSection("ExternalServices")
            .Get<ExternalServicesConfiguration>() ?? new();

        var httpClientConfig = configuration
            .GetSection("HttpClient")
            .Get<HttpClientConfiguration>() ?? new();

        // Configurar HttpClient para Python Agent
        // O Python Agent fornece mock dos dados CIoTD e executa comandos via Telnet/TCP
        services.AddHttpClient<IPythonAgentClient, PythonAgentClient>(client =>
        {
            client.BaseAddress = new Uri(externalServices.PythonAgent.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(externalServices.PythonAgent.Timeout);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddPolicyHandler(request => request.Method == HttpMethod.Get ? GetRetryPolicy(httpClientConfig) : Policy.NoOpAsync<HttpResponseMessage>());

        return services;
    }
    
    /// <summary>
    /// Cria uma política de retry com backoff exponencial para falhas transitórias HTTP.
    /// </summary>
    /// <param name="config">Configuração de retry.</param>
    /// <returns>Política de retry configurada.</returns>
    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(HttpClientConfiguration config)
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError() // Trata 5xx e 408
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests) // Trata 429
            .WaitAndRetryAsync(
                config.RetryCount,
                retryAttempt => TimeSpan.FromSeconds(
                    config.RetryDelaySeconds * Math.Pow(2, retryAttempt - 1)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    // Log de retry pode ser adicionado aqui se necessário
                });
    }
}

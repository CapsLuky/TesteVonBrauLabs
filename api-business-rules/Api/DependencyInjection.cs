//using Core.Generic.Models;

using Api.Services;
using Core.Generic.Model;
using Microsoft.Extensions.Options;

namespace Api;

/// <summary>
/// Classe de extensão para configuração de injeção de dependências da camada de API.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adiciona os serviços da camada de API ao contêiner de injeção de dependências.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <param name="configuration">Configuração da aplicação.</param>
    public static void AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddEndpoints()
            .AddAuthServices()
            .AddEnvironmentConfigurations(configuration);
    }
    
    /// <summary>
    /// Registra os serviços necessários para os endpoints da API.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <returns>A coleção de serviços atualizada.</returns>
    private static IServiceCollection AddEndpoints(this IServiceCollection services)
        => services
            .AddEndpointsApiExplorer();
    
    /// <summary>
    /// Registra os serviços de autenticação JWT.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <returns>A coleção de serviços atualizada.</returns>
    private static IServiceCollection AddAuthServices(this IServiceCollection services)
        => services
            .AddSingleton<IAuthService, AuthService>();
    
    /// <summary>
    /// Configura as URLs de ambiente e outras configurações externas da aplicação.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <param name="configuration">Configuração da aplicação.</param>
    /// <returns>A coleção de serviços atualizada.</returns>
    private static IServiceCollection AddEnvironmentConfigurations(this IServiceCollection services, IConfiguration configuration)
    {
  

        return services
            .AddSingleton(new EnvironmentIotApiUrl(configuration.GetConnectionString("UrlApiPytonIot") ?? String.Empty));
    }
}
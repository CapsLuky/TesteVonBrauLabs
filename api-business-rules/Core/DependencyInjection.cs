using Core.DeviceIot.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Core;

/// <summary>
/// Classe de extensão para configuração de injeção de dependências da camada Core.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adiciona os serviços da camada Core ao contêiner de injeção de dependências.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    public static void AddCore(this IServiceCollection services)
    {
        services
            .AddClerkServices();
        //.AddValidatorsServices();
    }

    /// <summary>
    /// Registra os serviços de negócio da aplicação.
    /// </summary>
    /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    /// <returns>A coleção de serviços atualizada.</returns>
    private static IServiceCollection AddClerkServices(this IServiceCollection services)
        => services
            .AddScoped<IDeviceService, DeviceService>();

    // /// <summary>
    // /// Registra os validadores FluentValidation da aplicação.
    // /// </summary>
    // /// <param name="services">Coleção de serviços do ASP.NET Core.</param>
    // /// <returns>A coleção de serviços atualizada.</returns>
    // private static IServiceCollection AddValidatorsServices(this IServiceCollection services)
    //     => services
    //         .AddTransient<IValidator<User>, UserValidator>();

}
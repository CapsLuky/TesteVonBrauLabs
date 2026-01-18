namespace Api.Endpoints;

/// <summary>
/// Define os endpoints da API para verificação de saúde (health checks).
/// </summary>
public static class HealthEndpoints
{
    /// <summary>
    /// Mapeia o endpoint de health check no roteador da aplicação.
    /// </summary>
    /// <param name="app">Construtor de rotas de endpoints.</param>
    /// <returns>O construtor de rotas atualizado com o endpoint de health.</returns>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", GetHealth)
            .WithName("Health")
            .WithSummary("Verifica o status de saúde da API")
            .Produces<HealthResponse>(200)
            .AllowAnonymous(); // Health endpoint deve ser acessível sem autenticação

        return app;
    }

    /// <summary>
    /// Endpoint de health check que retorna o status de saúde da API.
    /// </summary>
    /// <returns>Status de saúde da API.</returns>
    private static IResult GetHealth()
    {
        return Results.Ok(new HealthResponse("healthy"));
    }
}

/// <summary>
/// Resposta do health check contendo o status de saúde.
/// </summary>
/// <param name="Status">Status de saúde da API (ex: "healthy").</param>
public record HealthResponse(string Status);

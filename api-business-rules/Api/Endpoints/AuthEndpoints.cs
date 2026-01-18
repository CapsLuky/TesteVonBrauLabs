using Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

/// <summary>
/// Define os endpoints da API para autenticação JWT.
/// </summary>
public static class AuthEndpoints
{
    /// <summary>
    /// Mapeia todos os endpoints relacionados a autenticação no roteador da aplicação.
    /// </summary>
    /// <param name="app">Construtor de rotas de endpoints.</param>
    /// <returns>O construtor de rotas atualizado com os endpoints de autenticação.</returns>
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Authentication")
            .WithOpenApi();

        group.MapPost("/login", Login)
            .WithName("Login")
            .WithSummary("Autentica um usuário e retorna um token JWT")
            .Produces<LoginResponse>(200)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(401)
            .AllowAnonymous(); // Login endpoint deve ser acessível sem autenticação

        return app;
    }

    /// <summary>
    /// Endpoint de login que valida credenciais e retorna um token JWT.
    /// </summary>
    /// <param name="request">Requisição contendo username e password.</param>
    /// <param name="authService">Serviço de autenticação para validar credenciais e gerar tokens.</param>
    /// <param name="logger">Logger para registro de eventos.</param>
    /// <returns>Token JWT em caso de sucesso ou erro apropriado.</returns>
    private static IResult Login(
        [FromBody] LoginRequest request,
        [FromServices] IAuthService authService,
        [FromServices] ILogger<AuthEndpointsLoggerMarker> logger)
    {
        try
        {
            // Validar se as credenciais foram fornecidas
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                logger.LogWarning("Tentativa de login com credenciais vazias ou nulas");
                return Results.BadRequest(new ErrorResponse("Username and password are required"));
            }

            // Validar credenciais
            if (!authService.ValidateCredentials(request.Username, request.Password))
            {
                logger.LogWarning("Tentativa de login falhou para o usuário {Username}", request.Username);
                return Results.Unauthorized();
            }

            // Gerar token JWT
            var token = authService.GenerateToken(request.Username);

            logger.LogInformation("Login bem-sucedido para o usuário {Username}", request.Username);

            return Results.Ok(new LoginResponse(token));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao processar login");
            return Results.Problem(
                title: "Erro interno do servidor",
                detail: "Erro ao processar login",
                statusCode: 500);
        }
    }
}

/// <summary>
/// Requisição de login contendo credenciais do usuário.
/// </summary>
/// <param name="Username">Nome de usuário.</param>
/// <param name="Password">Senha do usuário.</param>
public record LoginRequest(string Username, string Password);

/// <summary>
/// Resposta de login bem-sucedido contendo o token JWT.
/// </summary>
/// <param name="Token">Token JWT gerado para o usuário autenticado.</param>
public record LoginResponse(string Token);

/// <summary>
/// Resposta de erro para requisições de autenticação.
/// </summary>
/// <param name="Error">Mensagem de erro descritiva.</param>
public record ErrorResponse(string Error);

/// <summary>
/// Classe marcadora utilizada para tipagem do logger dos endpoints de autenticação.
/// </summary>
public class AuthEndpointsLoggerMarker { }

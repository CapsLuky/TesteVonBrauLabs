using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Api.Services;

/// <summary>
/// Interface para serviço de autenticação JWT.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Gera um token JWT para o usuário especificado.
    /// </summary>
    /// <param name="username">Nome do usuário para incluir no token.</param>
    /// <returns>Token JWT assinado como string.</returns>
    string GenerateToken(string username);
    
    /// <summary>
    /// Valida as credenciais do usuário contra a configuração.
    /// </summary>
    /// <param name="username">Nome de usuário fornecido.</param>
    /// <param name="password">Senha fornecida.</param>
    /// <returns>True se as credenciais são válidas, false caso contrário.</returns>
    bool ValidateCredentials(string username, string password);
}

/// <summary>
/// Implementação do serviço de autenticação JWT.
/// Responsável por gerar tokens JWT e validar credenciais de usuário.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    /// <summary>
    /// Inicializa uma nova instância do <see cref="AuthService"/>.
    /// </summary>
    /// <param name="configuration">Configuração da aplicação para obter parâmetros JWT e credenciais.</param>
    /// <param name="logger">Logger para registrar operações do serviço.</param>
    public AuthService(IConfiguration configuration, ILogger<AuthService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Gera um token JWT com claims de usuário, expiração, issuer, audience e assinatura HS256.
    /// </summary>
    /// <param name="username">Nome do usuário para incluir no token.</param>
    /// <returns>Token JWT assinado como string.</returns>
    /// <exception cref="InvalidOperationException">Lançada quando a configuração JWT está incompleta.</exception>
    public string GenerateToken(string username)
    {
        // Obter configurações JWT
        var secretKey = _configuration["Jwt:SecretKey"];
        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];
        var expirationHours = _configuration.GetValue<int>("Jwt:ExpirationHours", 1);

        // Validar configurações obrigatórias
        if (string.IsNullOrEmpty(secretKey))
        {
            _logger.LogError("JWT SecretKey não está configurado em appsettings.json");
            throw new InvalidOperationException("JWT SecretKey is not configured");
        }

        if (string.IsNullOrEmpty(issuer))
        {
            _logger.LogError("JWT Issuer não está configurado em appsettings.json");
            throw new InvalidOperationException("JWT Issuer is not configured");
        }

        if (string.IsNullOrEmpty(audience))
        {
            _logger.LogError("JWT Audience não está configurado em appsettings.json");
            throw new InvalidOperationException("JWT Audience is not configured");
        }

        // Criar claims do token
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, username),
            new Claim(ClaimTypes.Name, username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Criar chave de assinatura
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Criar token
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(expirationHours),
            signingCredentials: credentials
        );

        // Serializar token para string
        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        _logger.LogInformation("Token JWT gerado com sucesso para o usuário {Username}", username);

        return tokenString;
    }

    /// <summary>
    /// Valida as credenciais do usuário contra os valores configurados em appsettings.json.
    /// </summary>
    /// <param name="username">Nome de usuário fornecido.</param>
    /// <param name="password">Senha fornecida.</param>
    /// <returns>True se as credenciais correspondem à configuração, false caso contrário.</returns>
    public bool ValidateCredentials(string username, string password)
    {
        // Obter credenciais válidas da configuração
        var validUsername = _configuration["Authentication:Username"];
        var validPassword = _configuration["Authentication:Password"];

        // Validar se as credenciais estão configuradas
        if (string.IsNullOrEmpty(validUsername) || string.IsNullOrEmpty(validPassword))
        {
            _logger.LogWarning("Credenciais de autenticação não estão configuradas em appsettings.json");
            return false;
        }

        // Comparar credenciais
        var isValid = username == validUsername && password == validPassword;

        if (isValid)
        {
            _logger.LogInformation("Credenciais validadas com sucesso para o usuário {Username}", username);
        }
        else
        {
            _logger.LogWarning("Tentativa de login falhou para o usuário {Username}", username);
        }

        return isValid;
    }
}

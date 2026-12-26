using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Api.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Unit.Test.Api.Services;

/// <summary>
/// Testes unitários para AuthService.
/// Valida geração de tokens JWT e validação de credenciais conforme Requirements 1.4, 1.5, 2.1, 2.2, 2.3, 2.4, 2.5.
/// </summary>
public class AuthServiceTest
{
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<ILogger<AuthService>> _mockLogger;

    /// <summary>
    /// Inicializa uma nova instância da classe AuthServiceTest.
    /// Configura os mocks necessários para os testes unitários.
    /// </summary>
    public AuthServiceTest()
    {
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<AuthService>>();

        // Configurar valores padrão para JWT
        _mockConfiguration.Setup(x => x["Jwt:SecretKey"])
            .Returns(System.Security.Cryptography.RandomNumberGenerator.GetHexString(64));
        _mockConfiguration.Setup(x => x["Jwt:Issuer"])
            .Returns("api-business-rules");
        _mockConfiguration.Setup(x => x["Jwt:Audience"])
            .Returns("api-business-rules-client");
        _mockConfiguration.Setup(x => x.GetSection("Jwt:ExpirationHours").Value)
            .Returns("1");

        // Configurar credenciais padrão
        _mockConfiguration.Setup(x => x["Authentication:Username"])
            .Returns("admin");
        _mockConfiguration.Setup(x => x["Authentication:Password"])
            .Returns("fixture-pass");
    }

    /// <summary>
    /// Cria uma instância do AuthService com configuração mockada.
    /// </summary>
    private AuthService CreateAuthService()
    {
        return new AuthService(_mockConfiguration.Object, _mockLogger.Object);
    }

    #region GenerateToken Tests

    /// <summary>
    /// Testa se GenerateToken cria um token JWT válido.
    /// Validates: Requirements 2.1, 2.5 - Token deve ser formato JWT válido (header.payload.signature)
    /// </summary>
    [Fact]
    public void GenerateToken_ShouldReturnValidJwtFormat()
    {
        // Arrange
        var authService = CreateAuthService();
        var username = "admin";

        // Act
        var token = authService.GenerateToken(username);

        // Assert
        token.Should().NotBeNullOrEmpty();
        token.Split('.').Should().HaveCount(3, "JWT deve ter formato header.payload.signature");
        
        // Verificar se é um JWT válido
        var handler = new JwtSecurityTokenHandler();
        handler.CanReadToken(token).Should().BeTrue("Token deve ser um JWT válido");
    }

    /// <summary>
    /// Testa se o token contém o claim de username correto.
    /// Validates: Requirement 2.1 - Token deve incluir username como claim
    /// </summary>
    [Fact]
    public void GenerateToken_ShouldContainUsernameClaim()
    {
        // Arrange
        var authService = CreateAuthService();
        var username = "admin";

        // Act
        var token = authService.GenerateToken(username);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        var subClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);
        subClaim.Should().NotBeNull();
        subClaim!.Value.Should().Be(username);
        
        var nameClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name);
        nameClaim.Should().NotBeNull();
        nameClaim!.Value.Should().Be(username);
    }

    /// <summary>
    /// Testa se o token contém o claim de expiração correto (1 hora).
    /// Validates: Requirements 1.5, 2.3 - Token deve ter expiração de 1 hora
    /// </summary>
    [Fact]
    public void GenerateToken_ShouldContainExpirationClaim()
    {
        // Arrange
        var authService = CreateAuthService();
        var username = "admin";
        var beforeGeneration = DateTime.UtcNow;

        // Act
        var token = authService.GenerateToken(username);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        jwtToken.ValidTo.Should().BeAfter(beforeGeneration);
        jwtToken.ValidTo.Should().BeCloseTo(beforeGeneration.AddHours(1), TimeSpan.FromSeconds(5));
    }

    /// <summary>
    /// Testa se o token contém issuer e audience corretos da configuração.
    /// Validates: Requirements 2.2 - Token deve incluir issuer e audience
    /// </summary>
    [Fact]
    public void GenerateToken_ShouldContainIssuerAndAudience()
    {
        // Arrange
        var authService = CreateAuthService();
        var username = "admin";

        // Act
        var token = authService.GenerateToken(username);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        jwtToken.Issuer.Should().Be("api-business-rules");
        jwtToken.Audiences.Should().Contain("api-business-rules-client");
    }

    /// <summary>
    /// Testa se o token é assinado com algoritmo HS256.
    /// Validates: Requirement 2.4 - Token deve usar algoritmo HS256
    /// </summary>
    [Fact]
    public void GenerateToken_ShouldUseHS256Algorithm()
    {
        // Arrange
        var authService = CreateAuthService();
        var username = "admin";

        // Act
        var token = authService.GenerateToken(username);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        jwtToken.SignatureAlgorithm.Should().Be("HS256");
    }

    /// <summary>
    /// Testa se GenerateToken lança exceção quando SecretKey está ausente.
    /// Validates: Requirement 6.5 - API deve falhar ao iniciar com configuração JWT ausente
    /// </summary>
    [Fact]
    public void GenerateToken_WhenSecretKeyMissing_ShouldThrowException()
    {
        // Arrange
        _mockConfiguration.Setup(x => x["Jwt:SecretKey"]).Returns((string?)null);
        var authService = CreateAuthService();

        // Act
        var act = () => authService.GenerateToken("admin");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*SecretKey*");
    }

    /// <summary>
    /// Testa se GenerateToken lança exceção quando Issuer está ausente.
    /// Validates: Requirement 6.5 - API deve falhar ao iniciar com configuração JWT ausente
    /// </summary>
    [Fact]
    public void GenerateToken_WhenIssuerMissing_ShouldThrowException()
    {
        // Arrange
        _mockConfiguration.Setup(x => x["Jwt:Issuer"]).Returns((string?)null);
        var authService = CreateAuthService();

        // Act
        var act = () => authService.GenerateToken("admin");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Issuer*");
    }

    /// <summary>
    /// Testa se GenerateToken lança exceção quando Audience está ausente.
    /// Validates: Requirement 6.5 - API deve falhar ao iniciar com configuração JWT ausente
    /// </summary>
    [Fact]
    public void GenerateToken_WhenAudienceMissing_ShouldThrowException()
    {
        // Arrange
        _mockConfiguration.Setup(x => x["Jwt:Audience"]).Returns((string?)null);
        var authService = CreateAuthService();

        // Act
        var act = () => authService.GenerateToken("admin");

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Audience*");
    }

    /// <summary>
    /// Testa se GenerateToken funciona com diferentes usernames.
    /// </summary>
    [Theory]
    [InlineData("admin")]
    [InlineData("user123")]
    [InlineData("test@example.com")]
    [InlineData("user-with-special-chars!@#")]
    public void GenerateToken_WithDifferentUsernames_ShouldGenerateValidTokens(string username)
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var token = authService.GenerateToken(username);

        // Assert
        token.Should().NotBeNullOrEmpty();
        
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        var nameClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name);
        nameClaim.Should().NotBeNull();
        nameClaim!.Value.Should().Be(username);
    }

    #endregion

    #region ValidateCredentials Tests

    /// <summary>
    /// Testa se ValidateCredentials retorna true para credenciais corretas.
    /// Validates: Requirement 1.4 - Validar credenciais contra appsettings.json
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithCorrectCredentials_ShouldReturnTrue()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("admin", "fixture-pass");

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Testa se ValidateCredentials retorna false para username incorreto.
    /// Validates: Requirement 1.2 - Credenciais inválidas devem retornar 401
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithIncorrectUsername_ShouldReturnFalse()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("wronguser", "fixture-pass");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Testa se ValidateCredentials retorna false para password incorreto.
    /// Validates: Requirement 1.2 - Credenciais inválidas devem retornar 401
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithIncorrectPassword_ShouldReturnFalse()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("admin", "wrongpassword");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Testa se ValidateCredentials retorna false para ambas credenciais incorretas.
    /// Validates: Requirement 1.2 - Credenciais inválidas devem retornar 401
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithBothIncorrect_ShouldReturnFalse()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("wronguser", "wrongpassword");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Testa se ValidateCredentials retorna false quando username está vazio.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithEmptyUsername_ShouldReturnFalse()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("", "fixture-pass");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Testa se ValidateCredentials retorna false quando password está vazio.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithEmptyPassword_ShouldReturnFalse()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("admin", "");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Testa se ValidateCredentials retorna false quando credenciais não estão configuradas.
    /// </summary>
    [Fact]
    public void ValidateCredentials_WhenCredentialsNotConfigured_ShouldReturnFalse()
    {
        // Arrange
        _mockConfiguration.Setup(x => x["Authentication:Username"]).Returns((string?)null);
        _mockConfiguration.Setup(x => x["Authentication:Password"]).Returns((string?)null);
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("admin", "fixture-pass");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Testa se ValidateCredentials é case-sensitive.
    /// </summary>
    [Fact]
    public void ValidateCredentials_ShouldBeCaseSensitive()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var resultUpperUsername = authService.ValidateCredentials("ADMIN", "fixture-pass");
        var resultUpperPassword = authService.ValidateCredentials("admin", "FIXTURE-PASS");

        // Assert
        resultUpperUsername.Should().BeFalse("Username deve ser case-sensitive");
        resultUpperPassword.Should().BeFalse("Password deve ser case-sensitive");
    }

    /// <summary>
    /// Testa se ValidateCredentials funciona com caracteres especiais no password.
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithSpecialCharactersInPassword_ShouldWork()
    {
        // Arrange
        _mockConfiguration.Setup(x => x["Authentication:Password"])
            .Returns("p@ssw0rd!#$%^&*()");
        var authService = CreateAuthService();

        // Act
        var result = authService.ValidateCredentials("admin", "p@ssw0rd!#$%^&*()");

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Testa se ValidateCredentials rejeita credenciais com espaços extras.
    /// </summary>
    [Fact]
    public void ValidateCredentials_WithWhitespace_ShouldReturnFalse()
    {
        // Arrange
        var authService = CreateAuthService();

        // Act
        var resultLeadingSpace = authService.ValidateCredentials(" admin", "fixture-pass");
        var resultTrailingSpace = authService.ValidateCredentials("admin ", "fixture-pass");
        var resultPasswordSpace = authService.ValidateCredentials("admin", " fixture-pass");

        // Assert
        resultLeadingSpace.Should().BeFalse("Espaço no início do username não deve ser aceito");
        resultTrailingSpace.Should().BeFalse("Espaço no final do username não deve ser aceito");
        resultPasswordSpace.Should().BeFalse("Espaço no início do password não deve ser aceito");
    }

    #endregion
}

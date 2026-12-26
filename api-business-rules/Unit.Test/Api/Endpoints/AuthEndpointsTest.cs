using Api.Endpoints;
using Api.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Unit.Test.Api.Endpoints;

/// <summary>
/// Testes unitários para AuthEndpoints.
/// Valida o endpoint de login conforme Requirements 1.1, 1.2, 1.3, 7.1, 7.2, 7.5.
/// </summary>
public class AuthEndpointsTest
{
    private readonly Mock<IAuthService> _mockAuthService;
    private readonly Mock<ILogger<AuthEndpointsLoggerMarker>> _mockLogger;

    /// <summary>
    /// Inicializa uma nova instância da classe AuthEndpointsTest.
    /// Configura os mocks necessários para os testes unitários.
    /// </summary>
    public AuthEndpointsTest()
    {
        _mockAuthService = new Mock<IAuthService>();
        _mockLogger = new Mock<ILogger<AuthEndpointsLoggerMarker>>();
    }

    #region Login Endpoint Tests

    /// <summary>
    /// Testa se login com credenciais válidas retorna 200 OK e um token JWT.
    /// Validates: Requirements 1.1, 7.2 - Login bem-sucedido deve retornar 200 OK com token
    /// </summary>
    [Fact]
    public void Login_WithValidCredentials_ShouldReturn200WithToken()
    {
        // Arrange
        var request = new LoginRequest("admin", "fixture-pass");
        var expectedToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.test.token";

        _mockAuthService.Setup(x => x.ValidateCredentials("admin", "fixture-pass"))
            .Returns(true);
        _mockAuthService.Setup(x => x.GenerateToken("admin"))
            .Returns(expectedToken);

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<Ok<LoginResponse>>();
        var okResult = (Ok<LoginResponse>)result;
        okResult.StatusCode.Should().Be(200);
        okResult.Value.Should().NotBeNull();
        okResult.Value!.Token.Should().Be(expectedToken);
    }

    /// <summary>
    /// Testa se login com credenciais inválidas retorna 401 Unauthorized.
    /// Validates: Requirement 1.2 - Credenciais inválidas devem retornar 401
    /// </summary>
    [Fact]
    public void Login_WithInvalidCredentials_ShouldReturn401()
    {
        // Arrange
        var request = new LoginRequest("admin", "wrongpassword");

        _mockAuthService.Setup(x => x.ValidateCredentials("admin", "wrongpassword"))
            .Returns(false);

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<UnauthorizedHttpResult>();
        var unauthorizedResult = (UnauthorizedHttpResult)result;
        unauthorizedResult.StatusCode.Should().Be(401);
    }

    /// <summary>
    /// Testa se login com username vazio retorna 400 Bad Request.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void Login_WithEmptyUsername_ShouldReturn400()
    {
        // Arrange
        var request = new LoginRequest("", "fixture-pass");

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().NotBeNull();
        badRequestResult.Value!.Error.Should().Contain("Username and password are required");
    }

    /// <summary>
    /// Testa se login com password vazio retorna 400 Bad Request.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void Login_WithEmptyPassword_ShouldReturn400()
    {
        // Arrange
        var request = new LoginRequest("admin", "");

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.StatusCode.Should().Be(400);
        badRequestResult.Value.Should().NotBeNull();
        badRequestResult.Value!.Error.Should().Contain("Username and password are required");
    }

    /// <summary>
    /// Testa se login com username null retorna 400 Bad Request.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void Login_WithNullUsername_ShouldReturn400()
    {
        // Arrange
        var request = new LoginRequest(null!, "fixture-pass");

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Testa se login com password null retorna 400 Bad Request.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void Login_WithNullPassword_ShouldReturn400()
    {
        // Arrange
        var request = new LoginRequest("admin", null!);

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Testa se login com username contendo apenas espaços retorna 400 Bad Request.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void Login_WithWhitespaceUsername_ShouldReturn400()
    {
        // Arrange
        var request = new LoginRequest("   ", "fixture-pass");

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Testa se login com password contendo apenas espaços retorna 400 Bad Request.
    /// Validates: Requirement 1.3 - Credenciais ausentes devem retornar 400
    /// </summary>
    [Fact]
    public void Login_WithWhitespacePassword_ShouldReturn400()
    {
        // Arrange
        var request = new LoginRequest("admin", "   ");

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.StatusCode.Should().Be(400);
    }

    /// <summary>
    /// Testa se a resposta de sucesso contém o campo token no formato JSON.
    /// Validates: Requirements 7.1, 7.2 - Resposta deve ser JSON com campo token
    /// </summary>
    [Fact]
    public void Login_SuccessResponse_ShouldContainTokenField()
    {
        // Arrange
        var request = new LoginRequest("admin", "fixture-pass");
        var expectedToken = "test.jwt.token";

        _mockAuthService.Setup(x => x.ValidateCredentials("admin", "fixture-pass"))
            .Returns(true);
        _mockAuthService.Setup(x => x.GenerateToken("admin"))
            .Returns(expectedToken);

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<Ok<LoginResponse>>();
        var okResult = (Ok<LoginResponse>)result;
        okResult.Value.Should().NotBeNull();
        okResult.Value!.Token.Should().NotBeNullOrEmpty();
        okResult.Value.Token.Should().Be(expectedToken);
    }

    /// <summary>
    /// Testa se a resposta de erro contém mensagem apropriada.
    /// Validates: Requirement 7.5 - Erro deve retornar JSON com mensagem apropriada
    /// </summary>
    [Fact]
    public void Login_ErrorResponse_ShouldContainErrorMessage()
    {
        // Arrange
        var request = new LoginRequest("", "fixture-pass");

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<BadRequest<ErrorResponse>>();
        var badRequestResult = (BadRequest<ErrorResponse>)result;
        badRequestResult.Value.Should().NotBeNull();
        badRequestResult.Value!.Error.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// Testa se o endpoint chama ValidateCredentials antes de GenerateToken.
    /// </summary>
    [Fact]
    public void Login_ShouldValidateCredentialsBeforeGeneratingToken()
    {
        // Arrange
        var request = new LoginRequest("admin", "fixture-pass");
        var callSequence = new List<string>();

        _mockAuthService.Setup(x => x.ValidateCredentials("admin", "fixture-pass"))
            .Returns(true)
            .Callback(() => callSequence.Add("ValidateCredentials"));
        
        _mockAuthService.Setup(x => x.GenerateToken("admin"))
            .Returns("token")
            .Callback(() => callSequence.Add("GenerateToken"));

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        callSequence.Should().HaveCount(2);
        callSequence[0].Should().Be("ValidateCredentials");
        callSequence[1].Should().Be("GenerateToken");
    }

    /// <summary>
    /// Testa se o endpoint não chama GenerateToken quando credenciais são inválidas.
    /// </summary>
    [Fact]
    public void Login_WithInvalidCredentials_ShouldNotGenerateToken()
    {
        // Arrange
        var request = new LoginRequest("admin", "wrongpassword");

        _mockAuthService.Setup(x => x.ValidateCredentials("admin", "wrongpassword"))
            .Returns(false);

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        _mockAuthService.Verify(x => x.GenerateToken(It.IsAny<string>()), Times.Never);
    }

    /// <summary>
    /// Testa se o endpoint lida com exceções do AuthService.
    /// </summary>
    [Fact]
    public void Login_WhenAuthServiceThrowsException_ShouldReturn500()
    {
        // Arrange
        var request = new LoginRequest("admin", "fixture-pass");

        _mockAuthService.Setup(x => x.ValidateCredentials("admin", "fixture-pass"))
            .Throws(new Exception("Database connection failed"));

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<ProblemHttpResult>();
        var problemResult = (ProblemHttpResult)result;
        problemResult.StatusCode.Should().Be(500);
    }

    /// <summary>
    /// Testa se diferentes usernames válidos são aceitos.
    /// </summary>
    [Theory]
    [InlineData("admin")]
    [InlineData("user123")]
    [InlineData("test@example.com")]
    [InlineData("user-with-dashes")]
    public void Login_WithDifferentValidUsernames_ShouldSucceed(string username)
    {
        // Arrange
        var request = new LoginRequest(username, "password123");
        var expectedToken = "test.jwt.token";

        _mockAuthService.Setup(x => x.ValidateCredentials(username, "password123"))
            .Returns(true);
        _mockAuthService.Setup(x => x.GenerateToken(username))
            .Returns(expectedToken);

        // Act
        var result = InvokeLoginEndpoint(request);

        // Assert
        result.Should().BeOfType<Ok<LoginResponse>>();
        var okResult = (Ok<LoginResponse>)result;
        okResult.Value!.Token.Should().Be(expectedToken);
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Invoca o endpoint de login usando reflexão para simular a chamada real.
    /// </summary>
    private IResult InvokeLoginEndpoint(LoginRequest request)
    {
        // Usar reflexão para invocar o método privado Login
        var endpointsType = typeof(AuthEndpoints);
        var loginMethod = endpointsType.GetMethod("Login", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        if (loginMethod == null)
        {
            throw new InvalidOperationException("Método Login não encontrado");
        }

        var result = loginMethod.Invoke(null, new object[] { request, _mockAuthService.Object, _mockLogger.Object });
        
        return (IResult)result!;
    }

    #endregion
}

using Api.Endpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace Unit.Test.Api.Endpoints;

/// <summary>
/// Testes unitários para HealthEndpoints.
/// Valida o endpoint de health check conforme Requirement 6.2.
/// </summary>
public class HealthEndpointsTest
{
    /// <summary>
    /// Testa se o endpoint /health retorna 200 OK com status "healthy".
    /// Validates: Requirement 6.2 - Health endpoint deve retornar 200 OK com JSON {"status": "healthy"}
    /// </summary>
    [Fact]
    public void GetHealth_ShouldReturn200WithHealthyStatus()
    {
        // Act
        var result = InvokeHealthEndpoint();

        // Assert
        result.Should().BeOfType<Ok<HealthResponse>>();
        var okResult = (Ok<HealthResponse>)result;
        okResult.StatusCode.Should().Be(200);
        okResult.Value.Should().NotBeNull();
        okResult.Value!.Status.Should().Be("healthy");
    }

    /// <summary>
    /// Testa se a resposta contém o campo status no formato correto.
    /// Validates: Requirement 6.2 - Resposta deve ser JSON com campo status
    /// </summary>
    [Fact]
    public void GetHealth_Response_ShouldContainStatusField()
    {
        // Act
        var result = InvokeHealthEndpoint();

        // Assert
        result.Should().BeOfType<Ok<HealthResponse>>();
        var okResult = (Ok<HealthResponse>)result;
        okResult.Value.Should().NotBeNull();
        okResult.Value!.Status.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// Testa se o endpoint sempre retorna sucesso (não depende de estado externo).
    /// </summary>
    [Fact]
    public void GetHealth_ShouldAlwaysReturnSuccess()
    {
        // Act - Chamar múltiplas vezes
        var result1 = InvokeHealthEndpoint();
        var result2 = InvokeHealthEndpoint();
        var result3 = InvokeHealthEndpoint();

        // Assert - Todas as chamadas devem retornar 200 OK
        result1.Should().BeOfType<Ok<HealthResponse>>();
        result2.Should().BeOfType<Ok<HealthResponse>>();
        result3.Should().BeOfType<Ok<HealthResponse>>();
    }

    #region Helper Methods

    /// <summary>
    /// Invoca o endpoint de health check usando reflexão para simular a chamada real.
    /// </summary>
    private IResult InvokeHealthEndpoint()
    {
        // Usar reflexão para invocar o método privado GetHealth
        var endpointsType = typeof(HealthEndpoints);
        var healthMethod = endpointsType.GetMethod("GetHealth", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        if (healthMethod == null)
        {
            throw new InvalidOperationException("Método GetHealth não encontrado");
        }

        var result = healthMethod.Invoke(null, null);
        
        return (IResult)result!;
    }

    #endregion
}

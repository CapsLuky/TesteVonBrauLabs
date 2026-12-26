using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Api.Endpoints;

namespace Integration.Test;

public sealed class DemoFactory : WebApplicationFactory<Program>
{
    private static readonly string Password = RandomNumberGenerator.GetHexString(40);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Authentication:Username", "tester")
            .UseSetting("Authentication:Password", Password)
            .UseSetting("Jwt:SecretKey", RandomNumberGenerator.GetHexString(64));
    }

    public static async Task Login(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("tester", Password));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", login!.Token);
    }
}

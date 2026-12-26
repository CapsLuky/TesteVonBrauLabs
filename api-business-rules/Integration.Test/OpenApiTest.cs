using System.Text.Json;
using Xunit;

namespace Integration.Test;

public class OpenApiTest
{
    [Fact]
    public async Task DeviceRoutesRequireBearerAndLoginIsPublic()
    {
        using var factory = new DemoFactory();
        using var client = factory.CreateClient();
        using var json = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var paths = json.RootElement.GetProperty("paths");
        Assert.False(paths.GetProperty("/api/auth/login").GetProperty("post").TryGetProperty("security", out _));
        Assert.True(paths.GetProperty("/api/device").GetProperty("get")
            .GetProperty("security")[0].TryGetProperty("Bearer", out _));
    }
}

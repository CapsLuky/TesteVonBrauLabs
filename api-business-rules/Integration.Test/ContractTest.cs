using System.Net;
using System.Net.Http.Json;
using Core.Common;
using Core.DeviceIot.Models;
using Xunit;

namespace Integration.Test;

public class ContractTest(DemoFactory factory) : IClassFixture<DemoFactory>
{
    [Theory]
    [InlineData("celsius", 24.5, "°C")]
    [InlineData("fahrenheit", 76.1, "°F")]
    public async Task ReadingPreservesStructuredDataAndLegacyResponse(string unit, double value, string symbol)
    {
        using var client = factory.CreateClient();
        await DemoFactory.Login(client);
        using var response = await client.PostAsJsonAsync("/api/device/sensor-temp-01/execute-command",
            new { command = "READ_TEMP", parameters = new { unit } });
        var result = await response.Content.ReadFromJsonAsync<Result<CommandExecutionResult>>();
        Assert.True(result.IsSuccess);
        var reading = result.Value!.Data!.Value;
        Assert.Equal(value, reading.GetProperty("value").GetDouble());
        Assert.Equal(symbol, reading.GetProperty("unit").GetString());
        Assert.True(reading.GetProperty("simulated").GetBoolean());
        Assert.Equal(TimeSpan.Zero, reading.GetProperty("timestamp").GetDateTimeOffset().Offset);
        Assert.True(result.Value.ExecutionTimeMs >= 0);
        Assert.NotEmpty(result.Value.Response);
    }

    [Fact]
    public async Task DemoRejectsWrites()
    {
        using var client = factory.CreateClient();
        await DemoFactory.Login(client);
        const string path = "/api/device";
        var device = new Device { Identifier = "demo", Description = "Test", Manufacturer = "Test" };
        foreach (var response in new[] {
            await client.PostAsJsonAsync(path, device),
            await client.PutAsJsonAsync(path + "/demo", device),
            await client.DeleteAsync(path + "/demo") })
        {
            using (response)
            {
                Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
                var result = await response.Content.ReadFromJsonAsync<Result<Device>>();
                Assert.Equal(ErrorCodes.NotSupported, result.Errors.Single().Code);
            }
        }
    }
}

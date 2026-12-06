using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Cruce.Tests;

public sealed class PublicAccessTests
{
    [Theory]
    [InlineData("127.0.0.1", "https")]
    [InlineData("::1", "https")]
    [InlineData("203.0.113.10", "http")]
    public async Task OnlyLocalConnectorCanForwardHttps(string remote, string expectedScheme)
    {
        await using var factory = new ProxyFactory();
        var options = factory.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>();
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("review.cruce.test");
        context.Request.Headers["X-Forwarded-Proto"] = "https";
        context.Request.Headers["X-Forwarded-Host"] = "attacker.example";
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, options);
        await middleware.Invoke(context);
        Assert.Equal(expectedScheme, context.Request.Scheme);
        Assert.Equal("review.cruce.test", context.Request.Host.Value);
    }

    [Fact]
    public async Task PublicHostIsExplicitAndApiStillRequiresLogin()
    {
        await using var factory = new ProxyFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        { BaseAddress = new Uri("https://review.cruce.test"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
        using var unknownHost = new HttpRequestMessage(HttpMethod.Get, "/api/session");
        unknownHost.Headers.Host = "attacker.example";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(unknownHost)).StatusCode);
    }

    private sealed class ProxyFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LocalProxy:Enabled"] = "true",
                ["AllowedHosts"] = "localhost;review.cruce.test"
            }));
        }
    }
}

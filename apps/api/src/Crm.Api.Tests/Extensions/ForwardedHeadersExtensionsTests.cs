using System.Net;
using System.Text.Json;
using Crm.Api.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Crm.Api.Tests.Extensions;

/// <summary>
/// Verifies <see cref="Api.Extensions.ForwardedHeadersExtensions"/> CIDR parsing and HTTP pipeline behavior
/// for trusted reverse proxies versus untrusted public clients.
/// </summary>
public class ForwardedHeadersExtensionsTests
{
    private static readonly string[] BaseJsonKnownNetworks = ["127.0.0.0/8", "10.0.0.0/8"];

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("10.0.0.5")]
    [InlineData("172.18.0.2")]
    [InlineData("192.168.1.25")]
    public async Task DefaultKnownNetworksShouldAcceptForwardedHeadersFromLoopbackAndPrivateProxies(string proxyIp)
    {
        var ct = TestContext.Current.CancellationToken;
        var configuration = new ConfigurationBuilder().Build();

        await using var app = await CreateProbeAppAsync(configuration, IPAddress.Parse(proxyIp), ct);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe");
        request.Headers.Add("X-Forwarded-For", "203.0.113.42");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var response = await client.SendAsync(request, ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        doc.RootElement.GetProperty("remoteIp").GetString().ShouldBe("203.0.113.42");
        doc.RootElement.GetProperty("scheme").GetString().ShouldBe("https");
    }

    [Fact]
    public async Task DefaultKnownNetworksShouldIgnoreForwardedHeadersFromPublicClientIp()
    {
        var ct = TestContext.Current.CancellationToken;
        var configuration = new ConfigurationBuilder().Build();

        await using var app = await CreateProbeAppAsync(configuration, IPAddress.Parse("198.51.100.10"), ct);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe");
        request.Headers.Add("X-Forwarded-For", "203.0.113.42");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var response = await client.SendAsync(request, ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        doc.RootElement.GetProperty("remoteIp").GetString().ShouldBe("198.51.100.10");
        doc.RootElement.GetProperty("scheme").GetString().ShouldBe("http");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CustomKnownNetworksShouldReplaceDefaultAndBaseConfigTrustedNetworks(bool hasBaseConfigNetworks)
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = new ConfigurationBuilder();
        if (hasBaseConfigNetworks)
        {
            builder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworks:0"] = "127.0.0.0/8",
                ["ForwardedHeaders:KnownNetworks:1"] = "172.16.0.0/12",
                ["ForwardedHeaders:KnownNetworks:2"] = "10.0.0.0/8",
            });
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworks:0"] = "198.51.100.0/24",
            })
            .Build();

        await using var trustedApp = await CreateProbeAppAsync(configuration, IPAddress.Parse("198.51.100.10"), ct);
        using var trustedClient = trustedApp.GetTestClient();
        using var trustedRequest = new HttpRequestMessage(HttpMethod.Get, "/probe");
        trustedRequest.Headers.Add("X-Forwarded-For", "203.0.113.7");
        trustedRequest.Headers.Add("X-Forwarded-Proto", "https");

        var trustedResponse = await trustedClient.SendAsync(trustedRequest, ct);
        using var trustedDoc = JsonDocument.Parse(await trustedResponse.Content.ReadAsStringAsync(ct));
        trustedDoc.RootElement.GetProperty("remoteIp").GetString().ShouldBe("203.0.113.7");
        trustedDoc.RootElement.GetProperty("scheme").GetString().ShouldBe("https");

        await using var untrustedDockerApp = await CreateProbeAppAsync(configuration, IPAddress.Parse("172.18.0.2"), ct);
        using var untrustedDockerClient = untrustedDockerApp.GetTestClient();
        using var untrustedDockerRequest = new HttpRequestMessage(HttpMethod.Get, "/probe");
        untrustedDockerRequest.Headers.Add("X-Forwarded-For", "203.0.113.7");
        untrustedDockerRequest.Headers.Add("X-Forwarded-Proto", "https");

        var untrustedDockerResponse = await untrustedDockerClient.SendAsync(untrustedDockerRequest, ct);
        using var untrustedDoc = JsonDocument.Parse(await untrustedDockerResponse.Content.ReadAsStringAsync(ct));
        untrustedDoc.RootElement.GetProperty("remoteIp").GetString().ShouldBe("172.18.0.2");
        untrustedDoc.RootElement.GetProperty("scheme").GetString().ShouldBe("http");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EmptyKnownNetworksShouldDisableAllForwardedHeaders(bool hasBaseConfigNetworks)
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = new ConfigurationBuilder();
        if (hasBaseConfigNetworks)
        {
            builder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworks:0"] = "127.0.0.0/8",
                ["ForwardedHeaders:KnownNetworks:1"] = "10.0.0.0/8",
            });
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworks"] = string.Empty,
            })
            .Build();

        await using var app = await CreateProbeAppAsync(configuration, IPAddress.Parse("127.0.0.1"), ct);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe");
        request.Headers.Add("X-Forwarded-For", "203.0.113.42");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var response = await client.SendAsync(request, ct);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        doc.RootElement.GetProperty("remoteIp").GetString().ShouldBe("127.0.0.1");
        doc.RootElement.GetProperty("scheme").GetString().ShouldBe("http");
    }

    [Fact]
    public async Task EmptyJsonKnownNetworksArrayShouldOverrideBaseConfigNetworks()
    {
        var ct = TestContext.Current.CancellationToken;
        using var baseStream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
        {
            ForwardedHeaders = new { KnownNetworks = BaseJsonKnownNetworks },
        }));
        using var overrideStream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
        {
            ForwardedHeaders = new { KnownNetworks = Array.Empty<string>() },
        }));

        var configuration = new ConfigurationBuilder()
            .AddJsonStream(baseStream)
            .AddJsonStream(overrideStream)
            .Build();

        await using var app = await CreateProbeAppAsync(configuration, IPAddress.Parse("127.0.0.1"), ct);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe");
        request.Headers.Add("X-Forwarded-For", "203.0.113.42");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var response = await client.SendAsync(request, ct);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        doc.RootElement.GetProperty("remoteIp").GetString().ShouldBe("127.0.0.1");
        doc.RootElement.GetProperty("scheme").GetString().ShouldBe("http");
    }

    [Theory]
    [InlineData("not-a-cidr")]
    [InlineData("10.0.0.1")]
    [InlineData("   ")]
    public void InvalidCidrEntryShouldThrowInvalidOperationException(string invalidCidr)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworks:0"] = invalidCidr,
            })
            .Build();

        Should.Throw<InvalidOperationException>(() =>
            Api.Extensions.ForwardedHeadersExtensions.ResolveKnownNetworks(configuration));
    }

    [Fact]
    public async Task DefaultForwardLimitShouldApplyOnlyTheEntryOfTheClosestProxy()
    {
        var ct = TestContext.Current.CancellationToken;
        var configuration = new ConfigurationBuilder().Build();

        var remoteIp = await GetRemoteIpBehindProxyChainAsync(configuration, "203.0.113.42, 172.18.0.3", ct);

        remoteIp.ShouldBe("172.18.0.3");
    }

    [Fact]
    public async Task ForwardLimitOfTwoShouldResolveTheClientBehindTwoTrustedProxies()
    {
        var ct = TestContext.Current.CancellationToken;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:ForwardLimit"] = "2",
            })
            .Build();

        var remoteIp = await GetRemoteIpBehindProxyChainAsync(configuration, "203.0.113.42, 172.18.0.3", ct);

        remoteIp.ShouldBe("203.0.113.42");
    }

    [Fact]
    public async Task ForwardLimitShouldNotTrustEntriesBeforeAnUntrustedHop()
    {
        var ct = TestContext.Current.CancellationToken;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:ForwardLimit"] = "2",
            })
            .Build();

        var remoteIp = await GetRemoteIpBehindProxyChainAsync(configuration, "203.0.113.42, 198.51.100.9", ct);

        remoteIp.ShouldBe("198.51.100.9");
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData("", 1)]
    [InlineData("2", 2)]
    [InlineData(" 3 ", 3)]
    public void ForwardLimitShouldDefaultToOneAndAcceptPositiveNumbers(string? configured, int expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:ForwardLimit"] = configured,
            })
            .Build();

        Api.Extensions.ForwardedHeadersExtensions.ResolveForwardLimit(configuration).ShouldBe(expected);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("two")]
    public void InvalidForwardLimitShouldThrowInvalidOperationException(string invalidLimit)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:ForwardLimit"] = invalidLimit,
            })
            .Build();

        Should.Throw<InvalidOperationException>(() =>
            Api.Extensions.ForwardedHeadersExtensions.ResolveForwardLimit(configuration));
    }

    /// <summary>
    /// Sends a request that reached the API from a reverse proxy at <c>172.18.0.2</c> (for example, Traefik)
    /// with the given <c>X-Forwarded-For</c> chain and returns the client address the API ends up with.
    /// </summary>
    private static async Task<string?> GetRemoteIpBehindProxyChainAsync(
        IConfiguration configuration,
        string forwardedFor,
        CancellationToken cancellationToken)
    {
        await using var app = await CreateProbeAppAsync(configuration, IPAddress.Parse("172.18.0.2"), cancellationToken);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe");
        request.Headers.Add("X-Forwarded-For", forwardedFor);

        var response = await client.SendAsync(request, cancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return doc.RootElement.GetProperty("remoteIp").GetString();
    }

    private static async Task<WebApplication> CreateProbeAppAsync(
        IConfiguration configuration,
        IPAddress remoteIp,
        CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddCustomForwardedHeaders(configuration);

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.Connection.RemoteIpAddress = remoteIp;
            await next();
        });
        app.UseForwardedHeaders();
        app.MapGet("/probe", (HttpContext context) => Results.Json(new
        {
            remoteIp = context.Connection.RemoteIpAddress?.ToString(),
            scheme = context.Request.Scheme,
        }));

        await app.StartAsync(cancellationToken);
        return app;
    }
}

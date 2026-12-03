using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crm.Api.Options;
using Crm.Api.Security;
using Crm.Api.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Crm.Api.Tests.Security;

/// <summary>
/// Unit and pipeline tests for <see cref="RequireAnonymousFirstAdminEnabledAttribute"/>
/// and <see cref="StrictJsonObjectConverter"/>.
/// </summary>
public class ApiSecurityAndSerializationTests
{
    private static readonly JsonSerializerOptions StrictWebJsonOptions = CreateStrictWebJsonOptions();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RequireAnonymousFirstAdminEnabledShouldShortCircuitBeforeModelValidationWhenDisabled(
        bool allowAnonymousFirstAdmin)
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.Configure<BootstrapOptions>(o => o.AllowAnonymousFirstAdmin = allowAnonymousFirstAdmin);
        builder.Services
            .AddControllers()
            .ConfigureApplicationPartManager(m =>
            {
                m.ApplicationParts.Clear();
                m.FeatureProviders.Add(new SingleControllerFeatureProvider(typeof(ProbeController)));
            });

        await using var app = builder.Build();
        app.MapControllers();
        await app.StartAsync(ct);

        using var client = app.GetTestClient();

        // Even with invalid/empty payload, disabled bootstrap must return 404 (before [ApiController] 400 validation).
        using var emptyContent = new StringContent(/*lang=json,strict*/ "{}", Encoding.UTF8, "application/json");
        var emptyResponse = await client.PostAsync("/test-bootstrap", emptyContent, ct);
        emptyResponse.StatusCode.ShouldBe(allowAnonymousFirstAdmin ? HttpStatusCode.BadRequest : HttpStatusCode.NotFound);

        using var validContent = new StringContent(/*lang=json,strict*/ """{"name":"Admin"}""", Encoding.UTF8, "application/json");
        var validResponse = await client.PostAsync("/test-bootstrap", validContent, ct);
        validResponse.StatusCode.ShouldBe(allowAnonymousFirstAdmin ? HttpStatusCode.OK : HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(/*lang=json,strict*/ "{\"a\":\"1\",\"a\":\"2\"}")]
    [InlineData(/*lang=json,strict*/ "{\"019a0000-0000-7000-8000-000000000001\":\"1\",\"019A0000-0000-7000-8000-000000000001\":\"2\"}")]
    [InlineData(/*lang=json,strict*/ "{\"nested\":{\"x\":\"1\",\"X\":\"2\"}}")]
    [InlineData(/*lang=json,strict*/ "{\"arr\":[{\"x\":1,\"X\":2}]}")]
    public void StrictJsonObjectConverterShouldRejectDuplicateAndCaseCollidingKeysWithJsonException(
        [StringSyntax(StringSyntaxAttribute.Json)] string json)
    {
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<JsonObject>(json, StrictWebJsonOptions));
    }

    [Fact]
    public void StrictJsonObjectConverterShouldRoundTripValidJsonObjects()
    {
        const string json = """{"fieldA":"value","fieldB":null,"nested":{"inner":"ok"},"list":["x","y"]}""";

        var parsed = JsonSerializer.Deserialize<JsonObject>(json, StrictWebJsonOptions);

        parsed.ShouldNotBeNull();
        parsed["fieldA"]!.GetValue<string>().ShouldBe("value");
        parsed["fieldB"].ShouldBeNull();
        parsed["nested"]!["inner"]!.GetValue<string>().ShouldBe("ok");
        parsed["list"]!.AsArray().Count.ShouldBe(2);

        string reserialized = JsonSerializer.Serialize(parsed, StrictWebJsonOptions);
        var reparsed = JsonSerializer.Deserialize<JsonObject>(reserialized, StrictWebJsonOptions);
        reparsed.ShouldNotBeNull();
        reparsed["fieldA"]!.GetValue<string>().ShouldBe("value");
        reparsed["nested"]!["inner"]!.GetValue<string>().ShouldBe("ok");
        reparsed["list"]!.AsArray().Count.ShouldBe(2);
    }

    [Fact]
    public async Task DuplicateKeysInJsonObjectRequestBodyShouldReturn400BadRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services
            .AddControllers()
            .ConfigureApplicationPartManager(m =>
            {
                m.ApplicationParts.Clear();
                m.FeatureProviders.Add(new SingleControllerFeatureProvider(typeof(ProbeController)));
            })
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new StrictJsonObjectConverter()));

        await using var app = builder.Build();
        app.MapControllers();
        await app.StartAsync(ct);

        using var client = app.GetTestClient();
        using var duplicateContent = new StringContent(
            /*lang=json,strict*/ """{"data":{"019a0000-0000-7000-8000-000000000001":"a","019A0000-0000-7000-8000-000000000001":"b"}}""",
            Encoding.UTF8,
            "application/json");

        var duplicateResponse = await client.PostAsync("/test-strict-json", duplicateContent, ct);
        duplicateResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        using var validContent = new StringContent(
            /*lang=json,strict*/ """{"data":{"019a0000-0000-7000-8000-000000000001":"a"}}""",
            Encoding.UTF8,
            "application/json");

        var validResponse = await client.PostAsync("/test-strict-json", validContent, ct);
        validResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static JsonSerializerOptions CreateStrictWebJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new StrictJsonObjectConverter());
        return options;
    }

    public sealed record ProbeRequest(JsonObject Data);

    public sealed record BootstrapProbeRequest([Required] string Name);

    [ApiController]
    public sealed class ProbeController : ControllerBase
    {
        [HttpPost("/test-strict-json")]
        public IActionResult Post([FromBody] ProbeRequest request)
            => Ok(request.Data.Count);

        [HttpPost("/test-bootstrap")]
        [RequireAnonymousFirstAdminEnabled]
        public IActionResult PostBootstrap([FromBody] BootstrapProbeRequest request)
            => Ok(request.Name);
    }

    private sealed class SingleControllerFeatureProvider(Type controllerType)
        : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
            => feature.Controllers.Add(System.Reflection.IntrospectionExtensions.GetTypeInfo(controllerType));
    }
}

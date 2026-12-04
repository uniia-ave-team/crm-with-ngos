using System.Globalization;
using Crm.Api.DemoMode;
using Crm.Api.Middleware;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;

namespace Crm.Api.Tests.DemoMode;

/// <summary>
/// Verifies that <see cref="GlobalExceptionHandler"/> reports a <see cref="DemoModeException"/> with its own
/// status, message and <c>errorCode</c> (which the web client reads) in any request language, instead of
/// the localized message for unexpected errors.
/// </summary>
public sealed class DemoModeProblemDetailsTests
{
    [Theory]
    [InlineData("uk")]
    [InlineData("en")]
    public async Task DemoModeErrorsShouldKeepTheirStatusMessageAndErrorCode(string cultureName)
    {
        var problemDetailsService = new CapturingProblemDetailsService();
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.EnvironmentName.Returns("Production");
        var handler = new GlobalExceptionHandler(problemDetailsService, Substitute.For<ILogger<GlobalExceptionHandler>>(), environment);
        var httpContext = new DefaultHttpContext();
        var exception = new DemoModeException(DemoErrorCodes.QuotaExceeded, StatusCodes.Status403Forbidden, DemoErrorCodes.QuotaExceededMessage);

        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            (await handler.TryHandleAsync(httpContext, exception, CancellationToken.None)).ShouldBeTrue();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
        }

        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        var problem = problemDetailsService.CapturedContext.ShouldNotBeNull().ProblemDetails;
        problem.Status.ShouldBe(StatusCodes.Status403Forbidden);
        problem.Detail.ShouldBe(DemoErrorCodes.QuotaExceededMessage);
        problem.Extensions[DemoErrorCodes.ExtensionKey].ShouldBe(DemoErrorCodes.QuotaExceeded);
        problem.Extensions.ShouldNotContainKey("code");
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetailsContext? CapturedContext { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            CapturedContext = context;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            CapturedContext = context;
            return ValueTask.FromResult(true);
        }
    }
}

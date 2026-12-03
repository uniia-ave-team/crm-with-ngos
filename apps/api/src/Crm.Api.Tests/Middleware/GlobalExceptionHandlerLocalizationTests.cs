using System.Globalization;
using System.Text.RegularExpressions;
using Crm.Api.Extensions;
using Crm.Api.Middleware;
using Crm.Application.Enums;
using Crm.Application.Exceptions;
using Crm.Domain.Entities;
using Crm.Domain.Exceptions;
using Crm.Domain.Resources;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;

namespace Crm.Api.Tests.Middleware;

/// <summary>
/// Verifies that <see cref="GlobalExceptionHandler"/> writes localized client-facing Problem Details responses
/// without exposing internal resource keys (<c>str00000</c>, ...), while keeping server logs strictly in English,
/// and verifies <see cref="LocalizationExtensions.AddCustomLocalization"/> configures <c>Accept-Language</c> culture resolution.
/// </summary>
public sealed partial class GlobalExceptionHandlerLocalizationTests
{
    [Theory]
    [InlineData("en", "Entity 'Project' with key '{0}' was not found.")]
    [InlineData("uk", "Сутність 'Project' із ключем '{0}' не знайдено.")]
    [InlineData("be", "Сутнасць 'Project' з ключом '{0}' не знойдзена.")]
    [InlineData("crh", "'{0}' anahtarlı 'Project' obyektı tapılmadı.")]
    public async Task TryHandleAsyncShouldWriteLocalizedDetailWithoutExposingResourceCodes(
        string cultureName,
        string expectedDetailTemplate)
    {
        // Arrange
        var handler = CreateProductionHandler(out var problemDetailsService);
        var httpContext = new DefaultHttpContext();
        var projectId = Guid.CreateVersion7();
        var exception = new EntityNotFoundException<Project>(projectId);

        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            // Act
            bool handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            // Assert
            handled.ShouldBeTrue();
            httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
            problemDetailsService.CapturedContext.ShouldNotBeNull();
            problemDetailsService.CapturedContext.ProblemDetails.Status.ShouldBe(StatusCodes.Status404NotFound);
            problemDetailsService.CapturedContext.ProblemDetails.Detail.ShouldBe(
                string.Format(CultureInfo.InvariantCulture, expectedDetailTemplate, projectId));
            exception.Message.ShouldBe($"Entity 'Project' with key '{projectId}' was not found.");
            problemDetailsService.CapturedContext.ProblemDetails.Extensions.ShouldNotContainKey("errorCode");
            problemDetailsService.CapturedContext.ProblemDetails.Extensions["code"].ShouldBe(nameof(ErrorCodes.EntityNotFoundByKey));
            ResourceCodePattern().IsMatch(problemDetailsService.CapturedContext.ProblemDetails.Detail ?? string.Empty).ShouldBeFalse();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    [Fact]
    public async Task TryHandleAsyncShouldResolveLocalizedValidationFailuresFromCustomState()
    {
        // Arrange
        var handler = CreateProductionHandler(out var problemDetailsService);
        var httpContext = new DefaultHttpContext();

        var failure = new ValidationFailure("Name", "Table name must not exceed 100 characters.")
        {
            ErrorCode = ErrorCodes.ValidationTableNameMaxLength,
            CustomState = LocalizedMessage.Create(ErrorCodes.ValidationTableNameMaxLength, 100),
        };
        var exception = new ValidationException([failure]);

        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk");

            // Act
            bool handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            // Assert
            handled.ShouldBeTrue();
            httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
            problemDetailsService.CapturedContext.ShouldNotBeNull();
            var validationProblem = problemDetailsService.CapturedContext.ProblemDetails.ShouldBeOfType<HttpValidationProblemDetails>();
            validationProblem.Errors.ShouldContainKey("Name");
            validationProblem.Errors["Name"].ShouldBe(["Назва таблиці не може перевищувати 100 символів."]);
            validationProblem.Extensions.ShouldNotContainKey("errorCode");
            validationProblem.Extensions["code"].ShouldBe("ValidationFailed");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    [Fact]
    public async Task TryHandleAsyncShouldUseLocalizedUnexpectedServerErrorInProduction()
    {
        // Arrange
        var handler = CreateProductionHandler(out var problemDetailsService);
        var httpContext = new DefaultHttpContext();
        var exception = new InvalidOperationException("Sensitive internal database diagnostic.");

        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

            // Act
            bool handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            // Assert
            handled.ShouldBeTrue();
            httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
            problemDetailsService.CapturedContext.ShouldNotBeNull();
            string detail = problemDetailsService.CapturedContext.ProblemDetails.Detail.ShouldNotBeNull();
            detail.ShouldBe(ErrorMessageResolver.FormatDefault(ErrorCodes.UnexpectedServerError));
            detail.ShouldNotContain("Sensitive internal");
            problemDetailsService.CapturedContext.ProblemDetails.Extensions.ShouldNotContainKey("stackTrace");
            problemDetailsService.CapturedContext.ProblemDetails.Extensions.ShouldNotContainKey("errorCode");
            problemDetailsService.CapturedContext.ProblemDetails.Extensions["code"].ShouldBe(nameof(ErrorCodes.UnexpectedServerError));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    [Fact]
    public async Task TryHandleAsyncShouldExposeStableSemanticCodesForIdentityErrorsRegardlessOfLanguage()
    {
        // Arrange
        var handler = CreateProductionHandler(out var problemDetailsService);
        var httpContext = new DefaultHttpContext();
        var exception = new UserOperationException(
            UserOperation.ChangePassword,
            new LocalizedMessageList([new LocalizedMessage(ErrorCodes.IdentityInvalidToken)]));

        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("uk");

            // Act
            bool handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            // Assert
            handled.ShouldBeTrue();
            httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
            problemDetailsService.CapturedContext.ShouldNotBeNull();
            var pd = problemDetailsService.CapturedContext.ProblemDetails;
            pd.Extensions["code"].ShouldBe(nameof(ErrorCodes.UserOperationFailed));
            pd.Extensions["codes"].ShouldBeOfType<string[]>().ShouldBe([nameof(ErrorCodes.IdentityInvalidToken)]);
            ResourceCodePattern().IsMatch(pd.Detail ?? string.Empty).ShouldBeFalse();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    [Fact]
    public async Task TryHandleAsyncShouldTreatBclUnauthorizedAccessExceptionAs500WithoutLeakingFilePath()
    {
        // Arrange
        var handler = CreateProductionHandler(out var problemDetailsService);
        var httpContext = new DefaultHttpContext();
        var exception = new UnauthorizedAccessException("Access to the path '/data/uploads/users/a.png' is denied.");

        // Act
        bool handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        handled.ShouldBeTrue();
        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        problemDetailsService.CapturedContext.ShouldNotBeNull();
        string detail = problemDetailsService.CapturedContext.ProblemDetails.Detail.ShouldNotBeNull();
        detail.ShouldNotContain("/data/uploads");
        problemDetailsService.CapturedContext.ProblemDetails.Extensions["code"].ShouldBe(nameof(ErrorCodes.UnexpectedServerError));
    }

    [Theory]
    [InlineData("uk-UA,uk;q=0.9,en;q=0.8", "uk")]
    [InlineData("be-BY,be;q=0.9", "be")]
    [InlineData("crh", "crh")]
    [InlineData("ja-JP,ja;q=0.9", "en")]
    public async Task RequestLocalizationMiddlewareShouldResolveCultureFromAcceptLanguageHeader(
        string acceptLanguageHeader,
        string expectedUiCulture)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCustomLocalization();
        using var provider = services.BuildServiceProvider();

        IOptions<RequestLocalizationOptions> options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>();
        ILoggerFactory loggerFactory = provider.GetRequiredService<ILoggerFactory>();

        string? resolvedCulture = null;
        string? resolvedUiCulture = null;
        var middleware = new RequestLocalizationMiddleware(
            _ =>
            {
                resolvedCulture = CultureInfo.CurrentCulture.Name;
                resolvedUiCulture = CultureInfo.CurrentUICulture.Name;
                return Task.CompletedTask;
            },
            options,
            loggerFactory);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.AcceptLanguage = acceptLanguageHeader;

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        resolvedCulture.ShouldBe(CultureInfo.InvariantCulture.Name);
        resolvedUiCulture.ShouldBe(expectedUiCulture);
    }

    [Fact]
    public void AddCustomLocalizationShouldConfigureAcceptLanguageProviderWithDiscoveredCultures()
    {
        // Arrange
        var services = new ServiceCollection();
        string expectedDefault = ErrorMessageResolver.GetDefaultCulture().Name;
        string[] expectedCultures = [.. ErrorMessageResolver.GetAvailableCultures().Select(c => c.Name)];

        // Act
        services.AddCustomLocalization();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        // Assert
        options.DefaultRequestCulture.Culture.ShouldBe(CultureInfo.InvariantCulture);
        options.DefaultRequestCulture.UICulture.Name.ShouldBe(expectedDefault);
        options.SupportedCultures.ShouldNotBeNull();
        options.SupportedCultures.ShouldBe([CultureInfo.InvariantCulture]);
        options.SupportedUICultures.ShouldNotBeNull();
        options.SupportedUICultures.Select(c => c.Name).ShouldBe(expectedCultures);
        options.FallBackToParentCultures.ShouldBeFalse();
        options.FallBackToParentUICultures.ShouldBeTrue();
        options.RequestCultureProviders.Count.ShouldBe(1);
        options.RequestCultureProviders[0].ShouldBeOfType<AcceptLanguageHeaderRequestCultureProvider>();
    }

    private static GlobalExceptionHandler CreateProductionHandler(out CapturingProblemDetailsService problemDetailsService)
    {
        problemDetailsService = new CapturingProblemDetailsService();
        var logger = Substitute.For<ILogger<GlobalExceptionHandler>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        var env = Substitute.For<IWebHostEnvironment>();
        env.EnvironmentName.Returns("Production");

        return new GlobalExceptionHandler(problemDetailsService, logger, env);
    }

    [GeneratedRegex(@"\bstr\d{5}\b", RegexOptions.CultureInvariant)]
    private static partial Regex ResourceCodePattern();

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

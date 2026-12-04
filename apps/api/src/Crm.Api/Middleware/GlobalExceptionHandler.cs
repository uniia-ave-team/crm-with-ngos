using Crm.Api.DemoMode;
using Crm.Api.Extensions;
using Crm.Application.Common.Consts;
using Crm.Application.Extensions;
using Crm.Domain.Exceptions;
using Crm.Domain.Resources;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Api.Middleware;

/// <summary>
/// Handles global exceptions and writes standardized Problem Details responses.
/// Server logs always record default neutral messages while client responses are localized
/// according to the active HTTP request's <c>Accept-Language</c> culture.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger,
    IWebHostEnvironment env)
    : IExceptionHandler
{
    private const string StackTraceExtensionKey = "stackTrace";
    private const string CodeExtensionKey = "code";
    private const string CodesExtensionKey = "codes";
    private const string ValidationFailedCode = "ValidationFailed";

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Demo mode errors live in the API layer and carry their own status code.
        var demoModeException = exception as DemoModeException;
        int statusCode = demoModeException?.StatusCode ?? exception.MapToStatusCode();
        bool isClientError = demoModeException is not null
            ? statusCode < StatusCodes.Status500InternalServerError
            : exception.IsClientError();

        httpContext.Response.StatusCode = statusCode;

        LogException(logger, exception, isClientError);

        ProblemDetails problemDetails = CreateProblemDetails(exception, statusCode, isClientError, env.IsDevelopment());

        if (demoModeException is not null)
        {
            // Demo mode errors are not localized: they carry a message written for the client and their own code.
            problemDetails.Detail = demoModeException.Message;
            problemDetails.Extensions[DemoErrorCodes.ExtensionKey] = demoModeException.ErrorCode;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails,
        });
    }

    private static ProblemDetails CreateProblemDetails(
        Exception exception,
        int statusCode,
        bool isClientError,
        bool isDev)
    {
        ProblemDetails problemDetails = exception switch
        {
            ValidationException validationEx => CreateValidationProblemDetails(validationEx, statusCode),
            _ => new ProblemDetails
            {
                Status = statusCode,
                Detail = GetDetailMessage(exception, isClientError, isDev),
            },
        };

        AttachErrorCodes(problemDetails, exception, isClientError);

        if (isDev && exception is not ValidationException)
        {
            problemDetails.Extensions[StackTraceExtensionKey] = exception.StackTrace;
        }

        return problemDetails;
    }

    /// <summary>
    /// Creates an <see cref="HttpValidationProblemDetails"/> instance without using reflection,
    /// localizing each <see cref="ValidationFailure"/> carrying a <see cref="LocalizedMessage"/> in <c>CustomState</c>.
    /// </summary>
    private static HttpValidationProblemDetails CreateValidationProblemDetails(ValidationException ex, int statusCode)
    {
        var errors = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(ResolveValidationErrorMessage).ToArray());

        return new HttpValidationProblemDetails(errors)
        {
            Status = statusCode,
        };
    }

    private static string ResolveValidationErrorMessage(ValidationFailure failure)
        => failure.CustomState is LocalizedMessage localized
            ? ErrorMessageResolver.FormatForCurrentCulture(localized)
            : failure.ErrorMessage;

    /// <summary>
    /// Attaches stable, culture-independent semantic error codes so clients never need to parse localized prose.
    /// Never exposes opaque internal <c>str00000</c> resource keys.
    /// </summary>
    private static void AttachErrorCodes(ProblemDetails problemDetails, Exception exception, bool isClientError)
    {
        switch (exception)
        {
            case ValidationException:
                problemDetails.Extensions[CodeExtensionKey] = ValidationFailedCode;
                break;

            case ILocalizableError localizable when isClientError:
                var (code, nestedCodes) = ErrorCodes.ResolveSemanticCodes(localizable.LocalizedMessage);
                if (code is not null)
                {
                    problemDetails.Extensions[CodeExtensionKey] = code;
                }

                if (nestedCodes.Length > 0)
                {
                    problemDetails.Extensions[CodesExtensionKey] = nestedCodes;
                }

                break;

            default:
                if (!isClientError)
                {
                    problemDetails.Extensions[CodeExtensionKey] = nameof(ErrorCodes.UnexpectedServerError);
                }

                break;
        }
    }

    /// <summary>
    /// Determines the safest localized detail message to expose to the client without leaking internal details or resource codes.
    /// </summary>
    private static string GetDetailMessage(Exception exception, bool isClientError, bool isDev)
        => (isClientError || isDev) && exception is ILocalizableError localizable
            ? ErrorMessageResolver.FormatForCurrentCulture(localizable.LocalizedMessage)
            : isDev
                ? exception.Message
                : ErrorMessageResolver.FormatForCurrentCulture(ErrorCodes.UnexpectedServerError);

    /// <summary>
    /// Routes the exception to the appropriate high-performance logger method.
    /// </summary>
    private static void LogException(ILogger logger, Exception exception, bool isClientError)
    {
        if (isClientError)
        {
            LogClientError(logger, exception.GetType().Name, exception.Message);
        }
        else
        {
            LogServerError(logger, exception, exception.GetType().Name, exception.Message);
        }
    }

    [LoggerMessage(EventId = LogEventIds.ClientError, Level = LogLevel.Warning, Message = "Client error occurred: {ExceptionType} - {Message}")]
    private static partial void LogClientError(ILogger logger, string exceptionType, string message);

    [LoggerMessage(EventId = LogEventIds.ServerError, Level = LogLevel.Error, Message = "Unhandled server exception: {ExceptionType} - {Message}")]
    private static partial void LogServerError(ILogger logger, Exception exception, string exceptionType, string message);
}

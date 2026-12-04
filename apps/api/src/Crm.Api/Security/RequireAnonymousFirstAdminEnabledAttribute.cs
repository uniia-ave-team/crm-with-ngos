using Crm.Api.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Crm.Api.Security;

/// <summary>
/// Resource filter that disables anonymous first-administrator bootstrap endpoints
/// before model binding and validation when <see cref="BootstrapOptions.AllowAnonymousFirstAdmin"/> is <see langword="false"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireAnonymousFirstAdminEnabledAttribute : Attribute, IResourceFilter
{
    /// <inheritdoc />
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var options = context.HttpContext.RequestServices
            .GetService<IOptions<BootstrapOptions>>()?.Value;

        if (options is { AllowAnonymousFirstAdmin: false })
        {
            context.Result = new StatusCodeResult(StatusCodes.Status404NotFound);
        }
    }

    /// <inheritdoc />
    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}

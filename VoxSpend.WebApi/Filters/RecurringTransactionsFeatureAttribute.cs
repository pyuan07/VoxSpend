using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Filters;

/// <summary>
/// Returns 404 when <c>FeatureFlags:EnableRecurringTransactions</c> is off. It runs as a resource
/// filter, before the controller is created, because the recurring transaction services are not
/// registered at all while the flag is off.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RecurringTransactionsFeatureAttribute : Attribute, IResourceFilter
{
    public const string FlagKey = "FeatureFlags:EnableRecurringTransactions";

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>(FlagKey, false))
        {
            context.Result = new NotFoundObjectResult(
                ApiResponse.IsError("Recurring transactions are not enabled."));
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
        // Nothing to do after the action.
    }
}

using Microsoft.AspNetCore.Mvc.Filters;
using AlAmwaj.Integration.SiteState;
using AlAmwaj.Services.Integration;
namespace AlAmwaj.Presentation.Filters;

public sealed class SiteStatusFilterAdmin(
    ISiteAccessDecisionService decisionService) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var decision = await decisionService.DecideAsync(
            SiteAccessSurface.Admin,
            context.HttpContext.User,
            context.HttpContext.RequestAborted);
        context.Result = SiteAccessFilterResponse.Create(context.HttpContext, decision);
        if (context.Result is null)
        {
            await next();
        }
    }
}


using System.Security.Claims;
using AlAmwaj.Integration.SiteState;
namespace AlAmwaj.Infrastructure.Integration.Services;

public interface ISiteAccessDecisionService
{
    Task<SiteAccessDecision> DecideAsync(
        SiteAccessSurface surface,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default);
}


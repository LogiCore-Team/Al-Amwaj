using AlAmwaj.Integration.SiteState;
namespace AlAmwaj.Infrastructure.Integration.Services;

public interface ISiteStateApplyService
{
    Task<SiteStateApplyResult> ApplyAsync(
        SiteStateSnapshotV1 snapshot,
        SiteStateDeliveryContext? delivery = null,
        CancellationToken cancellationToken = default);
}


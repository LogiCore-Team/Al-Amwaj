

namespace AlAmwaj.Services.Integration;

internal interface ILocalSiteRuntimeStateInvalidator
{
    void ObserveCommittedRevision(long revision);
    void InvalidateForCommittedDelivery();
}

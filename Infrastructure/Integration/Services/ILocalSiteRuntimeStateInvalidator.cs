namespace AlAmwaj.Infrastructure.Integration.Services;

internal interface ILocalSiteRuntimeStateInvalidator
{
    void ObserveCommittedRevision(long revision);
    void InvalidateForCommittedDelivery();
}


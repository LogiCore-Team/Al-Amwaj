namespace AlAmwaj.Infrastructure.Integration.SiteState;

public sealed class SiteStateContractValidationException : Exception
{
    public SiteStateContractValidationException(string message)
        : base(message)
    {
    }
}


namespace AlAmwaj.Integration.SiteState;

public sealed class SiteStateContractValidationException : Exception
{
    public SiteStateContractValidationException(string message)
        : base(message)
    {
    }
}

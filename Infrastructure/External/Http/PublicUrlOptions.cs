namespace AlAmwaj.Infrastructure.External.Http;

public sealed class PublicUrlOptions
{
    public const string SectionName = "PublicUrl";

    public string BaseUrl { get; set; } = string.Empty;
}


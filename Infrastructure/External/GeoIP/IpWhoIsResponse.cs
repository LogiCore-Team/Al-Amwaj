namespace AlAmwaj.Infrastructure.External.GeoIP{
    public class IpWhoIsResponse
    {
        public bool Success { get; set; }
        public string? Country { get; set; }
        public string? Region { get; set; }
        public string? City { get; set; }
    }
}


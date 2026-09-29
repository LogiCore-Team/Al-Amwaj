namespace AlAmwaj.Application.Services;

public static class StorefrontWhatsAppLinkBuilder
{
    private const string DeveloperWhatsAppNumber = "967775458250";

    public static string? BuildWholesaleContact(string? storePhone) =>
        BuildLink(storePhone, BuildWholesaleMessage());

    public static string? BuildStoreInquiry(string? storePhone) =>
        BuildLink(storePhone, BuildStoreInquiryMessage());

    public static string BuildDeveloperContact() =>
        BuildLink(DeveloperWhatsAppNumber, BuildDeveloperContactMessage())!;

    private static string BuildWholesaleMessage() =>
        "السلام عليكم،\n" +
        "أرغب في الاستفسار عن البيع بالجملة وأسعار الجملة لمعدات الصيد البحرية.\n" +
        "أرجو التواصل معي وتزويدي بالتفاصيل.";

    private static string BuildStoreInquiryMessage() =>
        "السلام عليكم،\n" +
        "أرغب في الاستفسار عن معدات الصيد المتوفرة لدى محلات الأمواج.";

    private static string BuildDeveloperContactMessage() =>
        "السلام عليكم،\n" +
        "أرغب في التواصل مع فريق تطوير الموقع بخصوص موقع محلات الأمواج.";

    private static string? BuildLink(string? phone, string message)
    {
        var normalizedPhone = string.Concat((phone ?? string.Empty).Where(char.IsDigit));
        return normalizedPhone.Length == 0
            ? null
            : $"https://wa.me/{normalizedPhone}?text={Uri.EscapeDataString(message)}";
    }
}

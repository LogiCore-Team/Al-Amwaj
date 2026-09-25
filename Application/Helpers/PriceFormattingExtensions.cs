using AlAmwaj.Services;
namespace AlAmwaj.Application.Helpers{
    public static class PriceFormattingExtensions
    {
        public static string ToYaqutPrice(this decimal amount, string? currencyCode = null)
        {
            return CurrencyHelper.Format(amount, currencyCode);
        }
        
        public static string ToYaqutPrice(this decimal? amount, string? currencyCode = null)
        {
            return CurrencyHelper.Format(amount, currencyCode);
        }

        public static string ToYaqutAmount(this decimal amount)
        {
            return amount.ToString(
                "#,##0.##",
                System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string ToYaqutAmount(this decimal? amount)
        {
            return amount.HasValue
                ? amount.Value.ToYaqutAmount()
                : "—";
        }

        public static string ToAmwajPrice(this decimal amount, string? currencyCode = null) => amount.ToYaqutPrice(currencyCode);
        public static string ToAmwajPrice(this decimal? amount, string? currencyCode = null) => amount.ToYaqutPrice(currencyCode);
        public static string ToPrice(this decimal amount, string? currencyCode = null) => amount.ToYaqutPrice(currencyCode);
        public static string ToPrice(this decimal? amount, string? currencyCode = null) => amount.ToYaqutPrice(currencyCode);
        public static string ToAmount(this decimal amount) => amount.ToYaqutAmount();
        public static string ToAmount(this decimal? amount) => amount.ToYaqutAmount();
    }
}


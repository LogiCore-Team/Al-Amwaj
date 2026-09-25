using System;
using System.ComponentModel.DataAnnotations.Schema;
namespace AlAmwaj.Core.Entities;

public partial class Product
{
    [NotMapped]
    public bool HasPromotion { get; set; } = false;

    [NotMapped]
    public int? PromotionId { get; set; }

    [NotMapped]
    public string? PromotionTitle { get; set; }

    [NotMapped]
    public string? PromotionType { get; set; }

    [NotMapped]
    public decimal OriginalPrice => Price;

    [NotMapped]
    public decimal DiscountAmount { get; set; } = 0;

    [NotMapped]
    public decimal FinalPrice => Price - DiscountAmount;

    [NotMapped]
    public decimal? DiscountPercentage => Price > 0 && DiscountAmount > 0 ? Math.Round((DiscountAmount / Price) * 100m, 2) : null;

    [NotMapped]
    public int? FreeQuantity { get; set; }

    [NotMapped]
    public int? BuyQuantity { get; set; }

    [NotMapped]
    public string? PromotionDescription { get; set; }

    [NotMapped]
    public string? PromotionBannerImage { get; set; }

    [NotMapped]
    public decimal? PromoDiscountValue { get; set; }

    [NotMapped]
    public decimal? OfferPrice { get; set; }

    [NotMapped]
    public decimal? MinimumAmount { get; set; }

    [NotMapped]
    public DateTimeOffset? PromotionStartDate { get; set; }

    [NotMapped]
    public DateTimeOffset? PromotionEndDate { get; set; }

    [NotMapped]
    public int? PromotionPriority { get; set; }
}


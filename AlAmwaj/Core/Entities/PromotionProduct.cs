using System;
namespace AlAmwaj.Core.Entities;

public partial class PromotionProduct
{
    public int PromotionId { get; set; }

    public int ProductId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Promotion Promotion { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}


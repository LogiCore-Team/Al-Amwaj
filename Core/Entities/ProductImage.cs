namespace AlAmwaj.Core.Entities;

public sealed class ProductImage
{
    public long Id { get; set; }

    public int ProductId { get; set; }

    public string ImageReference { get; set; } = null!;

    public short DisplayOrder { get; set; }

    public bool IsPrimary { get; set; }

    public Product Product { get; set; } = null!;
}


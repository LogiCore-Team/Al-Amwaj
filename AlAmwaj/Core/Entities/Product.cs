using System;
using System.Collections.Generic;
namespace AlAmwaj.Core.Entities;

public partial class Product
{
    public int Id { get; set; }

    public int Categoryid { get; set; }

    public string Name { get; set; } = null!;

    public string NormalizedName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public decimal YemeniPrice { get; set; }

    public decimal SaudiPrice { get; set; }

    public bool IsActive { get; set; } = true;

    public int Stockquantity { get; set; }

    public string StockUnit { get; set; } = "Piece";

    public int? VolumeMl { get; set; }

    public bool IsRetailEnabled { get; set; }

    public string? Imageurl { get; set; }

    public DateTime? Createdat { get; set; }

    public string? Brand { get; set; }

    public string? Company { get; set; }

    public int TotalSold { get; set; } = 0;

    public DateTime? SalesLastUpdatedAt { get; set; }

    public virtual ICollection<Cartitem> Cartitems { get; set; } = new List<Cartitem>();

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<Orderitem> Orderitems { get; set; } = new List<Orderitem>();

    public virtual ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();

    public virtual ICollection<ProductRetailPrice> RetailPrices { get; set; } = new List<ProductRetailPrice>();

    public virtual ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();

    public virtual ICollection<PromotionProduct> PromotionProducts { get; set; } = new List<PromotionProduct>();
}


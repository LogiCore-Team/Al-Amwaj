using System;
using System.Collections.Generic;
namespace AlAmwaj.Core.Entities;

public partial class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string NormalizedName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Imageurl { get; set; }

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    
    public virtual ICollection<PromotionCategory> PromotionCategories { get; set; } = new List<PromotionCategory>();
}


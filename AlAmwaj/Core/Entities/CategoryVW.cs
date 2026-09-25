using System;
using System.Collections.Generic;
namespace AlAmwaj.Core.Entities;

public partial class CategoryVW
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }
    public IFormFile? ImageFile { get; set; }

    public string? Existingimage { get; set; }
}


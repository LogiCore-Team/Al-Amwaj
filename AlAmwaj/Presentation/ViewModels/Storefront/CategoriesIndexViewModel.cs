using System;
using System.Collections.Generic;
using AlAmwaj.Application.Services.Caching.Dtos;

namespace AlAmwaj.Presentation.ViewModels.Storefront;

public class CategoriesIndexViewModel
{
    public IReadOnlyList<CategorySummaryDto> Categories { get; set; } = [];
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 6;
    public int TotalItems { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalItems / PageSize) : 1;

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
}

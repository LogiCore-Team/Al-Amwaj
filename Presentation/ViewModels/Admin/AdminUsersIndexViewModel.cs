namespace AlAmwaj.Presentation.ViewModels.Admin;

public class AdminUsersIndexViewModel
{
    public PagedResult<AlAmwaj.Core.Entities.Users.User> Users { get; init; } = new();
    public int TotalUsers { get; init; }
}


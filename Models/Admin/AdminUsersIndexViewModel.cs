using AlAmwaj.Models.UsersDatabase;

namespace AlAmwaj.Models.Admin;

public class AdminUsersIndexViewModel
{
    public PagedResult<AlAmwaj.Models.UsersDatabase.User> Users { get; init; } = new();
    public int TotalUsers { get; init; }
}

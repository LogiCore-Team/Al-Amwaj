using System.ComponentModel.DataAnnotations.Schema;
namespace AlAmwaj.Core.Entities.Users;

public partial class User
{
    [NotMapped]
    public string? Role { get; set; }

    [NotMapped]
    public int SearchNameSyncVersion { get; set; }

    [NotMapped]
    public bool IsBlocked => SearchNameSyncVersion == 1;
}


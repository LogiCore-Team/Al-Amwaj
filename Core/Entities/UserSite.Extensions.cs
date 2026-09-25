using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
namespace AlAmwaj.Core.Entities;

public partial class UserSite
{
    [NotMapped]
    public string? Name { get; set; }

    [NotMapped]
    public string? Phone { get; set; }

    [NotMapped]
    public string? Email { get; set; }

    [NotMapped]
    public AlAmwaj.Core.Entities.Users.User? User { get; set; }

    [NotMapped]
    public bool IsBlocked => SearchNameSyncVersion == 1;

    public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Securitylog> Securitylogs { get; set; } = new List<Securitylog>();
}


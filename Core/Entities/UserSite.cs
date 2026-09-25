using System;
using System.Collections.Generic;
namespace AlAmwaj.Core.Entities;

public partial class UserSite
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string? Role { get; set; }

    public int SearchNameSyncVersion { get; set; }
}



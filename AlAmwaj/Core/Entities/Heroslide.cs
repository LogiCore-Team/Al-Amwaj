using System.ComponentModel.DataAnnotations;
namespace AlAmwaj.Core.Entities;

public class Heroslide
{
    public int Id { get; set; }

    public int Storesettingsid { get; set; }

    [MaxLength(500)]
    public string? Pilltext { get; set; }

    [MaxLength(50)]
    public string? Pillpulsecolor { get; set; }

    [MaxLength(300)]
    public string Titlewhite { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Titleaccent { get; set; }

    [MaxLength(20)]
    public string? Titleaccentcolor { get; set; }

    public string? Description { get; set; }

    [MaxLength(100)]
    public string? Ctatext { get; set; }

    [MaxLength(500)]
    public string? Ctahref { get; set; }

    [MaxLength(500)]
    public string? Imageurl { get; set; }

    public bool Isactive { get; set; } = true;

    public int Displayorder { get; set; }

    public virtual Storesetting Storesettings { get; set; } = null!;
}

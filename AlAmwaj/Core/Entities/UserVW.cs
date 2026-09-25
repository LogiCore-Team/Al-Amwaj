namespace AlAmwaj.Core.Entities{
    public class UserVW
    {
        public string Name { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string Role { get; set; } = null!;

        public DateTime? Createdat { get; set; }

    }
}


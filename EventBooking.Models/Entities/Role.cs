namespace EventBooking.Models.Entities;

public class Role
{
    ///1 Admin, 2 Organizer, 3 User 
    public int RoleId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}

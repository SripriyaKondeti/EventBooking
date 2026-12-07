using EventBooking.Models.Entities;
using EventBooking.Models.Enums;

namespace EventBooking.Data.Seed;

/// <summary>
/// Predefined lookup rows inserted by the migrations (HasData).
/// Values must be constants: anything computed at runtime (DateTime.UtcNow, new Guid)
/// would make every new migration try to update these rows again.
/// The admin user is NOT seeded here: it is created at startup from configuration,
/// so no password ever ends up in a migration.
/// </summary>
internal static class SeedData
{
    private static readonly DateTime SeededAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static Role[] Roles =>
    [
        new() { RoleId = (int)UserRole.Admin, Name = nameof(UserRole.Admin), Description = "Manages users, categories, locations and all events" },
        new() { RoleId = (int)UserRole.Organizer, Name = nameof(UserRole.Organizer), Description = "Creates and manages their own events" },
        new() { RoleId = (int)UserRole.User, Name = nameof(UserRole.User), Description = "Browses and books events" },
    ];

    public static Category[] Categories =>
    [
        Category(1, "Technology", "Tech talks, meetups and hackathons", "technology"),
        Category(2, "Music", "Concerts, live gigs and music festivals", "music"),
        Category(3, "Sports", "Matches, marathons and sports meets", "sports"),
        Category(4, "College Festival", "Cultural and technical college fests", "college"),
        Category(5, "Business Conference", "Conferences, summits and expos", "business"),
        Category(6, "Training", "Workshops, bootcamps and certification courses", "training"),
    ];

    public static Location[] Locations =>
    [
        Location(1, "Hyderabad", "HITEX Exhibition Centre", "Izzat Nagar, Kondapur, Hyderabad 500084", "Telangana"),
        Location(2, "Hyderabad", "Shilpakala Vedika", "Hitech City Road, Madhapur, Hyderabad 500081", "Telangana"),
        Location(3, "Bengaluru", "Bangalore International Exhibition Centre", "Tumkur Road, Madavara, Bengaluru 562123", "Karnataka"),
        Location(4, "Bengaluru", "Palace Grounds", "Jayamahal Road, Vasanth Nagar, Bengaluru 560006", "Karnataka"),
        Location(5, "Chennai", "Chennai Trade Centre", "Mount Poonamallee Road, Nandambakkam, Chennai 600089", "Tamil Nadu"),
        Location(6, "Mumbai", "NESCO Centre", "Western Express Highway, Goregaon East, Mumbai 400063", "Maharashtra"),
        Location(7, "Pune", "Auto Cluster Exhibition Centre", "Old Mumbai-Pune Highway, Chinchwad, Pune 411019", "Maharashtra"),
    ];

    private static Category Category(int id, string name, string description, string iconName) => new()
    {
        CategoryId = id,
        Name = name,
        Description = description,
        IconName = iconName,
        IsActive = true,
        CreatedAt = SeededAt,
    };

    private static Location Location(int id, string city, string venue, string address, string state) => new()
    {
        LocationId = id,
        City = city,
        VenueName = venue,
        Address = address,
        State = state,
        IsActive = true,
        CreatedAt = SeededAt,
    };
}

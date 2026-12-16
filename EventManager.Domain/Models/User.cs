using EventManager.Domain.Enums;

namespace EventManager.Domain.Models;

public class User : BaseEntity
{
    public string Login { get; set; } = null!;
    public UserRole Role { get; set; }
    public string PasswordHash { get; set; } = null!;
    public List<Booking> Bookings { get; set; } = [];

    private User() { }

    public User(
        string login,
        UserRole role,
        string passwordHash,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        Guid? id = null) : base(id, createdAt, updatedAt)
    {
        Login = login;
        Role = role;
        PasswordHash = passwordHash;
    }
}

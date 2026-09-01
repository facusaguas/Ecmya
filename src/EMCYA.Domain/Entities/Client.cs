namespace EMCYA.Domain.Entities;

public class Client : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string? Address { get; set; }
    public string? Arca { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public int? CityId { get; set; }
    public City? City { get; set; }

    public ICollection<ArcaAccess> ArcaAccesses { get; set; } = [];
    public ICollection<ClientEmail> ClientEmails { get; set; } = [];
}

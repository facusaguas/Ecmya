namespace EMCYA.Domain.Entities;

public class ClientEmail : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
}

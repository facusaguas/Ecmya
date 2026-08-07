using EMCYA.Domain.Enums;

namespace EMCYA.Domain.Entities;

public class ArcaAccess : BaseEntity
{
    public string Description { get; set; } = string.Empty;
    public string Cuit { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public TaxRegistrationType TaxRegistrationType { get; set; }

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
}

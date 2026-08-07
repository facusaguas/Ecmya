namespace EMCYA.Domain.Entities;

public class City : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public int ProvinceId { get; set; }
    public Province Province { get; set; } = null!;

    public ICollection<Client> Clients { get; set; } = [];
}

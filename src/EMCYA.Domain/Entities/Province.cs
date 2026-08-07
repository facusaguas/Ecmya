namespace EMCYA.Domain.Entities;

public class Province : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public ICollection<City> Cities { get; set; } = [];
}

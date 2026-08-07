using System.ComponentModel.DataAnnotations;
using EMCYA.Domain.Enums;

namespace EMCYA.Application.DTOs;

public class ArcaAccessListItemDto
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Cuit { get; set; } = string.Empty;
    public string TaxRegistrationType { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ArcaAccessFormDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }

    [Required(ErrorMessage = "La descripción es requerida")]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "El CUIT es requerido")]
    [MaxLength(13)]
    public string Cuit { get; set; } = string.Empty;

    // Solo requerida en creación
    [MinLength(6, ErrorMessage = "Mínimo 6 caracteres")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "El tipo de inscripción es requerido")]
    public TaxRegistrationType TaxRegistrationType { get; set; }
}

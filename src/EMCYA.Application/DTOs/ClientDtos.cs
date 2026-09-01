using System.ComponentModel.DataAnnotations;

namespace EMCYA.Application.DTOs;

public class ClientListItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Company { get; set; }
    public string? City { get; set; }
    public string? Province { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Arca { get; set; }
    public string? ArcaCuit { get; set; }
    public string? ArcaPassword { get; set; }
}

public class ClientFormDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es requerido")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es requerido")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es requerido")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [MinLength(6, ErrorMessage = "Mínimo 6 caracteres")]
    public string? Password { get; set; }

    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden")]
    public string? ConfirmPassword { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Company { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(13)]
    public string? Arca { get; set; }

    public int? ProvinceId { get; set; }
    public int? CityId { get; set; }

    public bool IsActive { get; set; } = true;

    public List<ProvinceOptionDto> Provinces { get; set; } = [];
    public List<CityOptionDto> Cities { get; set; } = [];

    // Accesos Arca (solo lectura en el form, el ABM es por AJAX)
    public List<ArcaAccessListItemDto> ArcaAccesses { get; set; } = [];
    
    // Emails del cliente (solo lectura en el form, el ABM es por AJAX)
    public List<ClientEmailListItemDto> ClientEmails { get; set; } = [];
}

public class ProvinceOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CityOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

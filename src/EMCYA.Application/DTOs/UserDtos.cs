namespace EMCYA.Application.DTOs;

public class UserListItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserFormDto
{
    public int Id { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El nombre es requerido")]
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El apellido es requerido")]
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El email es requerido")]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    public string Email { get; set; } = string.Empty;

    // Solo requerida en creación
    [System.ComponentModel.DataAnnotations.MinLength(6, ErrorMessage = "Mínimo 6 caracteres")]
    public string? Password { get; set; }

    [System.ComponentModel.DataAnnotations.Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden")]
    public string? ConfirmPassword { get; set; }

    [System.ComponentModel.DataAnnotations.Required]
    public int RoleId { get; set; }

    public bool IsActive { get; set; } = true;

    public List<RoleOptionDto> Roles { get; set; } = [];
}

public class RoleOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

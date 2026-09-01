using System.ComponentModel.DataAnnotations;

namespace EMCYA.Application.DTOs;

public class ClientEmailListItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ClientEmailFormDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }

    [Required(ErrorMessage = "El nombre es requerido")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es requerido")]
    [EmailAddress(ErrorMessage = "Formato de email inválido")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;
}

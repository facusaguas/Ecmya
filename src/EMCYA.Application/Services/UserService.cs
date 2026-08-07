using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db) => _db = db;

    public async Task<List<UserListItemDto>> GetAllAsync() =>
        await _db.Users
            .Include(u => u.Role)
            .OrderBy(u => u.FirstName)
            .Select(u => new UserListItemDto
            {
                Id          = u.Id,
                FullName    = $"{u.FirstName} {u.LastName}",
                Email       = u.Email,
                Role        = u.Role.Name,
                IsActive    = u.IsActive,
                LastLoginAt = u.LastLoginAt,
                CreatedAt   = u.CreatedAt
            })
            .ToListAsync();

    public async Task<UserFormDto?> GetByIdAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user is null) return null;

        return new UserFormDto
        {
            Id        = user.Id,
            FirstName = user.FirstName,
            LastName  = user.LastName,
            Email     = user.Email,
            RoleId    = user.RoleId,
            IsActive  = user.IsActive,
            Roles     = await GetRolesAsync()
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(UserFormDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
            return (false, "El email ya está registrado.");

        if (string.IsNullOrWhiteSpace(dto.Password))
            return (false, "La contraseña es requerida.");

        _db.Users.Add(new User
        {
            FirstName    = dto.FirstName,
            LastName     = dto.LastName,
            Email        = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 11),
            RoleId       = dto.RoleId,
            IsActive     = dto.IsActive,
            CreatedAt    = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(UserFormDto dto)
    {
        var user = await _db.Users.FindAsync(dto.Id);
        if (user is null) return (false, "Usuario no encontrado.");

        if (await _db.Users.AnyAsync(u => u.Email == dto.Email && u.Id != dto.Id))
            return (false, "El email ya está en uso por otro usuario.");

        user.FirstName  = dto.FirstName;
        user.LastName   = dto.LastName;
        user.Email      = dto.Email;
        user.RoleId     = dto.RoleId;
        user.IsActive   = dto.IsActive;
        user.UpdatedAt  = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(dto.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 11);

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user is null) return (false, "Usuario no encontrado.");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<List<RoleOptionDto>> GetRolesAsync() =>
        await _db.Roles
            .Where(r => r.Name != "Cliente")
            .Select(r => new RoleOptionDto { Id = r.Id, Name = r.Name })
            .ToListAsync();
}

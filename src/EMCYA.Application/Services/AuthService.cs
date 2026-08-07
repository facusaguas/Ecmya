using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;

    public AuthService(AppDbContext db) => _db = db;

    public async Task<LoginResultDto> LoginAsync(LoginDto dto)
    {
        // Buscar en usuarios (Admin / Colaborador)
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);

        if (user != null && VerifyHash(dto.Password, user.PasswordHash))
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return new LoginResultDto(true, null, user.Id, $"{user.FirstName} {user.LastName}", user.Role.Name);
        }

        // Buscar en clientes
        var client = await _db.Clients
            .Include(c => c.Role)
            .FirstOrDefaultAsync(c => c.Email == dto.Email && c.IsActive);

        if (client != null && VerifyHash(dto.Password, client.PasswordHash))
        {
            client.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return new LoginResultDto(true, null, client.Id, $"{client.FirstName} {client.LastName}", client.Role.Name);
        }

        return new LoginResultDto(false, "Email o contraseña incorrectos.", null, null, null);
    }

    private static bool VerifyHash(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }
}

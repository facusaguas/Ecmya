using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Domain.Interfaces;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class ArcaAccessService : IArcaAccessService
{
    private readonly AppDbContext _db;
    private readonly IEncryptionService _encryption;

    public ArcaAccessService(AppDbContext db, IEncryptionService encryption)
    {
        _db         = db;
        _encryption = encryption;
    }

    public async Task<List<ArcaAccessListItemDto>> GetByClientAsync(int clientId)
    {
        var accesses = await _db.ArcaAccesses
            .Where(a => a.ClientId == clientId)
            .OrderBy(a => a.Description)
            .ToListAsync();

        return accesses.Select(a => new ArcaAccessListItemDto
        {
            Id                  = a.Id,
            Description         = a.Description,
            Cuit                = a.Cuit,
            TaxRegistrationType = a.TaxRegistrationType.ToString(),
            Password            = _encryption.Decrypt(a.PasswordHash),
            CreatedAt           = a.CreatedAt
        }).ToList();
    }

    public async Task<ArcaAccessFormDto?> GetByIdAsync(int id)
    {
        var access = await _db.ArcaAccesses.FindAsync(id);
        if (access is null) return null;

        return new ArcaAccessFormDto
        {
            Id                  = access.Id,
            ClientId            = access.ClientId,
            Description         = access.Description,
            Cuit                = access.Cuit,
            Password            = _encryption.Decrypt(access.PasswordHash), // Incluir contraseña desencriptada
            TaxRegistrationType = access.TaxRegistrationType
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(ArcaAccessFormDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Password))
            return (false, "La contraseña es requerida.");

        _db.ArcaAccesses.Add(new ArcaAccess
        {
            ClientId            = dto.ClientId,
            Description         = dto.Description,
            Cuit                = dto.Cuit,
            PasswordHash        = _encryption.Encrypt(dto.Password),
            TaxRegistrationType = dto.TaxRegistrationType,
            CreatedAt           = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(ArcaAccessFormDto dto)
    {
        var access = await _db.ArcaAccesses.FindAsync(dto.Id);
        if (access is null) return (false, "Acceso no encontrado.");

        access.Description         = dto.Description;
        access.Cuit                = dto.Cuit;
        access.TaxRegistrationType = dto.TaxRegistrationType;
        access.UpdatedAt           = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(dto.Password))
            access.PasswordHash = _encryption.Encrypt(dto.Password);

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var access = await _db.ArcaAccesses.FindAsync(id);
        if (access is null) return (false, "Acceso no encontrado.");

        _db.ArcaAccesses.Remove(access);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}

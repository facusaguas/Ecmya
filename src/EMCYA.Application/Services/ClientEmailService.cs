using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class ClientEmailService : IClientEmailService
{
    private readonly AppDbContext _db;

    public ClientEmailService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ClientEmailListItemDto>> GetByClientAsync(int clientId)
    {
        var emails = await _db.ClientEmails
            .Where(e => e.ClientId == clientId)
            .OrderBy(e => e.Name)
            .ToListAsync();

        return emails.Select(e => new ClientEmailListItemDto
        {
            Id        = e.Id,
            Name      = e.Name,
            Email     = e.Email,
            CreatedAt = e.CreatedAt
        }).ToList();
    }

    public async Task<ClientEmailFormDto?> GetByIdAsync(int id)
    {
        var email = await _db.ClientEmails.FindAsync(id);
        if (email is null) return null;

        return new ClientEmailFormDto
        {
            Id       = email.Id,
            ClientId = email.ClientId,
            Name     = email.Name,
            Email    = email.Email
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(ClientEmailFormDto dto)
    {
        // Validar email único por cliente
        var exists = await _db.ClientEmails
            .AnyAsync(e => e.ClientId == dto.ClientId && e.Email.ToLower() == dto.Email.ToLower());
        
        if (exists)
            return (false, "Ya existe un email con esta dirección para este cliente.");

        _db.ClientEmails.Add(new ClientEmail
        {
            ClientId  = dto.ClientId,
            Name      = dto.Name,
            Email     = dto.Email,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(ClientEmailFormDto dto)
    {
        var email = await _db.ClientEmails.FindAsync(dto.Id);
        if (email is null) return (false, "Email no encontrado.");

        // Validar email único por cliente (excluyendo el actual)
        var exists = await _db.ClientEmails
            .AnyAsync(e => e.ClientId == dto.ClientId && 
                          e.Email.ToLower() == dto.Email.ToLower() && 
                          e.Id != dto.Id);
        
        if (exists)
            return (false, "Ya existe un email con esta dirección para este cliente.");

        email.Name      = dto.Name;
        email.Email     = dto.Email;
        email.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var email = await _db.ClientEmails.FindAsync(id);
        if (email is null) return (false, "Email no encontrado.");

        _db.ClientEmails.Remove(email);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}

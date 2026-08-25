using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Domain.Interfaces;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class ClientService : IClientService
{
    private readonly AppDbContext _db;
    private readonly IEncryptionService _encryption;

    public ClientService(AppDbContext db, IEncryptionService encryption)
    {
        _db         = db;
        _encryption = encryption;
    }

    public async Task<List<ClientListItemDto>> GetAllAsync(string? companyFilter = null)
    {
        var query = _db.Clients
            .Include(c => c.City).ThenInclude(ci => ci!.Province)
            .Include(c => c.ArcaAccesses)
            .AsQueryable();

        // Si hay filtro, aplicar búsqueda amplia primero en BD
        string? normalizedFilter = null;
        if (!string.IsNullOrWhiteSpace(companyFilter))
        {
            normalizedFilter = RemoveAccents(companyFilter.ToLower());
            // Usamos ILIKE para búsqueda case-insensitive en PostgreSQL
            query = query.Where(c => c.Company != null && 
                EF.Functions.ILike(c.Company, $"%{companyFilter}%"));
        }

        var clients = await query
            .OrderBy(c => c.FirstName)
            .Select(c => new
            {
                c.Id,
                FullName = $"{c.FirstName} {c.LastName}",
                c.Arca,
                c.Email,
                c.Company,
                City = c.City != null ? c.City.Name : null,
                Province = c.City != null ? c.City.Province.Name : null,
                c.IsActive,
                c.LastLoginAt,
                c.CreatedAt,
                FirstArcaAccess = c.ArcaAccesses.OrderBy(a => a.Id).FirstOrDefault()
            })
            .ToListAsync();

        // Filtrar en memoria si necesitamos ignorar acentos
        if (normalizedFilter != null)
        {
            clients = clients.Where(c => 
                c.Company != null && 
                RemoveAccents(c.Company.ToLower()).Contains(normalizedFilter)
            ).ToList();
        }

        return clients.Select(c => new ClientListItemDto
        {
            Id = c.Id,
            FullName = c.FullName,
            Email = c.Email,
            Company = c.Company,
            Arca = c.Arca,
            City = c.City,
            Province = c.Province,
            IsActive = c.IsActive,
            LastLoginAt = c.LastLoginAt,
            CreatedAt = c.CreatedAt,
            ArcaCuit = c.FirstArcaAccess?.Cuit,
            ArcaPassword = c.FirstArcaAccess != null ? _encryption.Decrypt(c.FirstArcaAccess.PasswordHash) : null
        }).ToList();
    }

    public async Task<ClientFormDto?> GetByIdAsync(int id)
    {
        var client = await _db.Clients
            .Include(c => c.City)
            .Include(c => c.ArcaAccesses)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (client is null) return null;

        return new ClientFormDto
        {
            Id         = client.Id,
            FirstName  = client.FirstName,
            LastName   = client.LastName,
            Email      = client.Email,
            Phone      = client.Phone,
            Company    = client.Company,
            Address    = client.Address,
            Arca       = client.Arca,
            ProvinceId = client.City?.ProvinceId,
            CityId     = client.CityId,
            IsActive   = client.IsActive,
            Provinces  = await GetProvincesAsync(),
            Cities     = client.City != null ? await GetCitiesByProvinceAsync(client.City.ProvinceId) : [],
            ArcaAccesses = client.ArcaAccesses
                .OrderBy(a => a.Description)
                .Select(a => new ArcaAccessListItemDto
                {
                    Id                  = a.Id,
                    Description         = a.Description,
                    Cuit                = a.Cuit,
                    TaxRegistrationType = a.TaxRegistrationType.ToString(),
                    Password            = _encryption.Decrypt(a.PasswordHash),
                    CreatedAt           = a.CreatedAt
                }).ToList()
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(ClientFormDto dto)
    {
        if (await _db.Clients.AnyAsync(c => c.Email == dto.Email))
            return (false, "El email ya está registrado.");

        if (string.IsNullOrWhiteSpace(dto.Password))
            return (false, "La contraseña es requerida.");

        var roleCliente = await _db.Roles.FirstAsync(r => r.Name == "Cliente");

        _db.Clients.Add(new Client
        {
            FirstName    = dto.FirstName,
            LastName     = dto.LastName,
            Email        = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 11),
            Phone        = dto.Phone,
            Company      = dto.Company,
            Address      = dto.Address,
            Arca         = dto.Arca,
            CityId       = dto.CityId,
            RoleId       = roleCliente.Id,
            IsActive     = dto.IsActive,
            CreatedAt    = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(ClientFormDto dto)
    {
        var client = await _db.Clients.FindAsync(dto.Id);
        if (client is null) return (false, "Cliente no encontrado.");

        if (await _db.Clients.AnyAsync(c => c.Email == dto.Email && c.Id != dto.Id))
            return (false, "El email ya está en uso por otro cliente.");

        client.FirstName  = dto.FirstName;
        client.LastName   = dto.LastName;
        client.Email      = dto.Email;
        client.Phone      = dto.Phone;
        client.Company    = dto.Company;
        client.Address    = dto.Address;
        client.Arca       = dto.Arca;
        client.CityId     = dto.CityId;
        client.IsActive   = dto.IsActive;
        client.UpdatedAt  = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(dto.Password))
            client.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 11);

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client is null) return (false, "Cliente no encontrado.");

        _db.Clients.Remove(client);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<List<ProvinceOptionDto>> GetProvincesAsync() =>
        await _db.Provinces
            .OrderBy(p => p.Name)
            .Select(p => new ProvinceOptionDto { Id = p.Id, Name = p.Name })
            .ToListAsync();

    public async Task<List<CityOptionDto>> GetCitiesByProvinceAsync(int provinceId) =>
        await _db.Cities
            .Where(c => c.ProvinceId == provinceId)
            .OrderBy(c => c.Name)
            .Select(c => new CityOptionDto { Id = c.Id, Name = c.Name })
            .ToListAsync();

    private static string RemoveAccents(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var normalizedString = text.Normalize(System.Text.NormalizationForm.FormD);
        var stringBuilder = new System.Text.StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        return stringBuilder.ToString().Normalize(System.Text.NormalizationForm.FormC);
    }
}

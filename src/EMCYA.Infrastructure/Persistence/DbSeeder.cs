using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await FixInvalidHashesAsync(db);

        if (!await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new User
                {
                    FirstName    = "Admin",
                    LastName     = "EMCYA",
                    Email        = "admin@emcya.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@1234", workFactor: 11),
                    IsActive     = true,
                    RoleId       = 1,
                    CreatedAt    = DateTime.UtcNow
                },
                new User
                {
                    FirstName    = "Juan",
                    LastName     = "Pérez",
                    Email        = "colaborador@emcya.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Colaborador@1234", workFactor: 11),
                    IsActive     = true,
                    RoleId       = 2,
                    CreatedAt    = DateTime.UtcNow
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Clients.AnyAsync())
        {
            db.Clients.Add(new Client
            {
                FirstName    = "María",
                LastName     = "García",
                Email        = "cliente@emcya.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Cliente@1234", workFactor: 11),
                IsActive     = true,
                RoleId       = 3,
                CreatedAt    = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }

    // Detecta registros con hashes que no son BCrypt válidos ($2a$ / $2b$) y los corrige
    private static async Task FixInvalidHashesAsync(AppDbContext db)
    {
        var invalidUsers = await db.Users
            .Where(u => !u.PasswordHash.StartsWith("$2a$") && !u.PasswordHash.StartsWith("$2b$"))
            .ToListAsync();

        foreach (var u in invalidUsers)
            db.Users.Remove(u);

        var invalidClients = await db.Clients
            .Where(c => !c.PasswordHash.StartsWith("$2a$") && !c.PasswordHash.StartsWith("$2b$"))
            .ToListAsync();

        foreach (var c in invalidClients)
            db.Clients.Remove(c);

        if (invalidUsers.Count > 0 || invalidClients.Count > 0)
            await db.SaveChangesAsync();
    }
}

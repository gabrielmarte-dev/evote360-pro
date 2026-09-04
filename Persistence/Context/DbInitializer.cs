using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace Persistence.Context;
public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // Asegurar que la base de datos esté migrada
        await context.Database.MigrateAsync();
        // Sembrar usuarios por defecto si la tabla está vacía
        if (!await context.Users.AnyAsync())
        {
            var adminUser = new User
            {
                FirstName = "Admin",
                LastName = "System",
                Email = "admin@evote360.pro",
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("111111"),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var leaderUser = new User
            {
                FirstName = "Dirigente",
                LastName = "De Prueba",
                Email = "dirigente@evote360.pro",
                Username = "dirigente",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("111111"),
                Role = UserRole.Leader,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await context.Users.AddRangeAsync(adminUser, leaderUser);
            await context.SaveChangesAsync();
        }
    }
}

using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.WebApi.Seeders;

[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
public class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var logger = scope.ServiceProvider.GetRequiredService<ILogger<DatabaseSeeder>>();

        try
        {
            await context.Database.MigrateAsync();

            await SeedAdminUser(userRepository, unitOfWork, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database");

            throw;
        }
    }

    private static async Task SeedAdminUser(IUserRepository userRepository, IUnitOfWork unitOfWork, ILogger logger)
    {
        const string adminEmail = "admin@yourdomain.com";

        var adminExists = await userRepository.ExistsByEmailAsync(adminEmail);

        if (adminExists)
        {
            logger.LogInformation("Admin user already exists. Skipping creation.");

            return;
        }

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Admin@123");

        var adminUser = User.Create(firstname: "System", lastname: "Admin", email: adminEmail,
            hashPassword: hashedPassword, role: Roles.Admin);

        await userRepository.InsertUserAsync(adminUser);

        var result = await unitOfWork.SaveChangesAsync();

        if (result)
        {
            logger.LogInformation("Admin user created successfully with email: {Email}", adminEmail);
        }
        else
        {
            logger.LogError("Failed to create admin user");
        }
    }
}
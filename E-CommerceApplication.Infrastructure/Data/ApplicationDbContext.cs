using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new UserEntityCreationConfiguration());

        modelBuilder.ApplyConfiguration(new ProductEntityCreationConfiguration());
        
        modelBuilder.ApplyConfiguration(new OrderEntityCreationConfiguration());

        modelBuilder.ApplyConfiguration(new PaymentEntityCreationConfiguration());

        modelBuilder.ApplyConfiguration(new CartEntityCreationConfiguration());

        modelBuilder.ApplyConfiguration(new CartItemEntityCreationConfiguration());
    }
}
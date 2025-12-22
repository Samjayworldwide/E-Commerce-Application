using E_CommerceApplication.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_CommerceApplication.Infrastructure.Configurations;

public class UserEntityCreationConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.FirstName)
            .HasColumnName("firstname")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.LastName)
            .HasColumnName("lastname")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.Email)
            .HasColumnName("email")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.Password)
            .HasColumnName("password")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.RefreshToken)
            .HasColumnName("refresh_token");

        builder.Property(x => x.RefreshTokenExpiryTime)
            .HasColumnName("refresh_token_expiry_time");

        builder.Property(x => x.Role)
            .HasColumnName("role")
            .IsRequired();

        builder.Property(x => x.CreatedOn)
            .HasColumnName("created_on")
            .IsRequired();

        builder.Property(x => x.ModifiedOn)
            .HasColumnName("modified_on");

        builder.HasIndex(x => x.Email).IsUnique();

        builder.HasMany(x => x.Orders)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Payments)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
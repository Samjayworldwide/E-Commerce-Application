using E_CommerceApplication.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_CommerceApplication.Infrastructure.Configurations;

public class OrderEntityCreationConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasColumnName("user_id");

        builder.Property(x => x.TotalAmount)
            .HasColumnName("total_amount")
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(x => x.OrderStatus)
            .HasColumnName("order_status")
            .IsRequired();

        builder.Property(x => x.CustomerEmail)
            .HasColumnName("customer_email")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.CustomerFirstname)
            .HasColumnName("customer_firstname")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.CustomerLastname)
            .HasColumnName("customer_lastname")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.CustomerPhoneNumber)
            .HasColumnName("customer_phone_number")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.ShippingCountry)
            .HasColumnName("shipping_country")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.ShippingState)
            .HasColumnName("shipping_state")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.ShippingCity)
            .HasColumnName("shipping_city")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.ShippingAddress)
            .HasColumnName("shipping_address")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.PaidAt)
            .HasColumnName("paid_at");

        builder.Property(x => x.CancelledAt)
            .HasColumnName("cancelled_at");

        builder.Property(x => x.CreatedOn)
            .HasColumnName("created_on")
            .IsRequired();

        builder.Property(x => x.ModifiedOn)
            .HasColumnName("modified_on");
        
        builder.HasMany(x => x.CartItems)
            .WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UserId);
    }
}
using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(customer => customer.CustomerUniqueId).HasMaxLength(32);
        builder.Property(customer => customer.FullName).HasMaxLength(120).IsRequired();
        builder.Property(customer => customer.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.Property(customer => customer.Email).HasMaxLength(120);
        builder.Property(customer => customer.Address).HasMaxLength(300);
        builder.Property(customer => customer.Gender).HasMaxLength(30);
        builder.Property(customer => customer.Nationality).HasMaxLength(80);
        builder.Property(customer => customer.AlternatePhoneNumber).HasMaxLength(30);
        builder.Property(customer => customer.EmergencyContactName).HasMaxLength(120);
        builder.Property(customer => customer.EmergencyContactNumber).HasMaxLength(30);
        builder.Property(customer => customer.GuestType).HasMaxLength(50);
        builder.Property(customer => customer.CompanyName).HasMaxLength(120);
        builder.Property(customer => customer.CustomerGst).HasMaxLength(30);
        builder.Property(customer => customer.IdProofType).HasMaxLength(80);
        builder.Property(customer => customer.IdProofNumber).HasMaxLength(80);
        builder.Property(customer => customer.DiscountAmount).HasPrecision(18, 2);
        builder.Property(customer => customer.PhotoPath).HasMaxLength(300);
        builder.Property(customer => customer.IdProofFilePath).HasMaxLength(300);
        builder.Property(customer => customer.SignaturePath).HasMaxLength(300);
        builder.Property(customer => customer.SignatureTypedName).HasMaxLength(120);
        builder.Property(customer => customer.Preferences).HasMaxLength(500);
        builder.Property(customer => customer.Notes).HasMaxLength(500);

        builder.HasIndex(customer => customer.CustomerUniqueId)
            .IsUnique()
            .HasFilter("[CustomerUniqueId] IS NOT NULL");
    }
}

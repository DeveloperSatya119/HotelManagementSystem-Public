using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class SystemConfiguration :
    IEntityTypeConfiguration<Role>,
    IEntityTypeConfiguration<Amenity>,
    IEntityTypeConfiguration<ApplicationSetting>,
    IEntityTypeConfiguration<UserMenuPermission>,
    IEntityTypeConfiguration<BusinessDay>,
    IEntityTypeConfiguration<AuditLog>,
    IEntityTypeConfiguration<CheckIn>,
    IEntityTypeConfiguration<CheckOut>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.Property(role => role.Name).HasMaxLength(50).IsRequired();
        builder.HasIndex(role => role.Name).IsUnique();
    }

    public void Configure(EntityTypeBuilder<Amenity> builder)
    {
        builder.Property(amenity => amenity.Name).HasMaxLength(80).IsRequired();
    }

    public void Configure(EntityTypeBuilder<ApplicationSetting> builder)
    {
        builder.Property(setting => setting.Key).HasMaxLength(100).IsRequired();
        builder.Property(setting => setting.Value).HasMaxLength(500).IsRequired();
        builder.HasIndex(setting => setting.Key).IsUnique();
    }

    public void Configure(EntityTypeBuilder<UserMenuPermission> builder)
    {
        builder.Property(permission => permission.MenuKey).HasMaxLength(80).IsRequired();
        builder.HasIndex(permission => new { permission.UserId, permission.MenuKey }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<BusinessDay> builder)
    {
        builder.HasIndex(day => day.BusinessDate).IsUnique();
        builder.Property(day => day.StartedBy).HasMaxLength(100).IsRequired();
        builder.Property(day => day.ClosedBy).HasMaxLength(100);
    }

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(log => log.Action).HasMaxLength(80).IsRequired();
        builder.Property(log => log.EntityName).HasMaxLength(80).IsRequired();
        builder.Property(log => log.UserName).HasMaxLength(100);
    }

    public void Configure(EntityTypeBuilder<CheckIn> builder)
    {
        builder.Property(checkIn => checkIn.Notes).HasMaxLength(500);
    }

    public void Configure(EntityTypeBuilder<CheckOut> builder)
    {
        builder.Property(checkOut => checkOut.FinalAmount).HasPrecision(18, 2);
        builder.Property(checkOut => checkOut.Notes).HasMaxLength(500);
    }
}

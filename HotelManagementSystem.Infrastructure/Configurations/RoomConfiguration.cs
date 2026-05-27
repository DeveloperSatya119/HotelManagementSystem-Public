using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(room => room.RoomNumber)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(room => room.RoomNumber)
            .IsUnique();

        builder.Property(room => room.RatePerNight)
            .HasPrecision(18, 2);

        builder.Property(room => room.MaxOccupancy)
            .HasDefaultValue(2);

        builder.Property(room => room.BedType)
            .HasMaxLength(80)
            .HasDefaultValue(string.Empty);

        builder.Property(room => room.DoorLockCode)
            .HasMaxLength(80);

        builder.Property(room => room.Description)
            .HasMaxLength(500);

        builder.Property(room => room.Status)
            .HasConversion<string>()
            .HasMaxLength(30);
    }
}

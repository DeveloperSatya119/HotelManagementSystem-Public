using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.Property(roomType => roomType.Name)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(roomType => roomType.BaseRate)
            .HasPrecision(18, 2);

    }
}

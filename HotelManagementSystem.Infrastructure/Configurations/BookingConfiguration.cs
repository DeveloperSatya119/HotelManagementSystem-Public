using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(booking => booking.AdvanceAmount)
            .HasPrecision(18, 2);

        builder.Property(booking => booking.Status)
            .HasConversion<string>()
            .HasMaxLength(30);
    }
}

public sealed class BookingGuestConfiguration : IEntityTypeConfiguration<BookingGuest>
{
    public void Configure(EntityTypeBuilder<BookingGuest> builder)
    {
        builder.HasIndex(guest => new { guest.BookingId, guest.CustomerId }).IsUnique();

        builder.Property(guest => guest.RelationshipToPrimary)
            .HasMaxLength(60);

        builder.HasOne(guest => guest.Booking)
            .WithMany(booking => booking.Guests)
            .HasForeignKey(guest => guest.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(guest => guest.Customer)
            .WithMany()
            .HasForeignKey(guest => guest.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

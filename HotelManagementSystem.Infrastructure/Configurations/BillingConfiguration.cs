using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class BillingConfiguration :
    IEntityTypeConfiguration<Payment>,
    IEntityTypeConfiguration<Invoice>,
    IEntityTypeConfiguration<InvoiceLineItem>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(payment => payment.Amount).HasPrecision(18, 2);
        builder.Property(payment => payment.PaymentMode).HasMaxLength(30);
    }

    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(invoice => invoice.InvoiceNumber).HasMaxLength(40).IsRequired();
        builder.Property(invoice => invoice.PaymentMode).HasMaxLength(30);
        builder.Property(invoice => invoice.SubTotal).HasPrecision(18, 2);
        builder.Property(invoice => invoice.TaxAmount).HasPrecision(18, 2);
        builder.Property(invoice => invoice.RestaurantAmount).HasPrecision(18, 2);
        builder.Property(invoice => invoice.AmenitiesAmount).HasPrecision(18, 2);
        builder.Property(invoice => invoice.TotalAmount).HasPrecision(18, 2);
    }

    public void Configure(EntityTypeBuilder<InvoiceLineItem> builder)
    {
        builder.Property(item => item.Category).HasMaxLength(30).IsRequired();
        builder.Property(item => item.ItemName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Quantity).HasPrecision(18, 2);
        builder.Property(item => item.Price).HasPrecision(18, 2);
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.TaxRate).HasPrecision(18, 2);
        builder.Property(item => item.TaxAmount).HasPrecision(18, 2);
        builder.Property(item => item.TotalAmount).HasPrecision(18, 2);

        builder.HasOne(item => item.Invoice)
            .WithMany(invoice => invoice.LineItems)
            .HasForeignKey(item => item.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

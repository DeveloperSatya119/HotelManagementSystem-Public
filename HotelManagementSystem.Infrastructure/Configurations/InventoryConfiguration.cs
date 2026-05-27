using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class InventoryConfiguration :
    IEntityTypeConfiguration<InventoryCategory>,
    IEntityTypeConfiguration<InventorySupplier>,
    IEntityTypeConfiguration<InventoryItem>,
    IEntityTypeConfiguration<InventoryTransaction>,
    IEntityTypeConfiguration<InventoryPurchaseOrder>
{
    public void Configure(EntityTypeBuilder<InventoryCategory> builder)
    {
        builder.Property(category => category.Name).HasMaxLength(80).IsRequired();
        builder.Property(category => category.Description).HasMaxLength(300);
        builder.HasIndex(category => category.Name).IsUnique();
    }

    public void Configure(EntityTypeBuilder<InventorySupplier> builder)
    {
        builder.Property(supplier => supplier.Name).HasMaxLength(120).IsRequired();
        builder.Property(supplier => supplier.Category).HasMaxLength(80).IsRequired();
        builder.Property(supplier => supplier.ContactNumber).HasMaxLength(30);
        builder.Property(supplier => supplier.PaymentTerms).HasMaxLength(80);
        builder.HasIndex(supplier => supplier.Name).IsUnique();
    }

    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.Property(item => item.Sku).HasMaxLength(40).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(120).IsRequired();
        builder.Property(item => item.Unit).HasMaxLength(30).IsRequired();
        builder.Property(item => item.OpeningStock).HasPrecision(18, 2);
        builder.Property(item => item.ReorderLevel).HasPrecision(18, 2);
        builder.Property(item => item.UnitCost).HasPrecision(18, 2);
        builder.HasIndex(item => item.Sku).IsUnique();
    }

    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.Property(transaction => transaction.TransactionType).HasMaxLength(20).IsRequired();
        builder.Property(transaction => transaction.Quantity).HasPrecision(18, 2);
        builder.Property(transaction => transaction.ReferenceNumber).HasMaxLength(50).IsRequired();
        builder.Property(transaction => transaction.Department).HasMaxLength(80);
        builder.Property(transaction => transaction.PerformedBy).HasMaxLength(100);
        builder.Property(transaction => transaction.Notes).HasMaxLength(500);
        builder.HasIndex(transaction => transaction.TransactionDate);
    }

    public void Configure(EntityTypeBuilder<InventoryPurchaseOrder> builder)
    {
        builder.Property(order => order.PurchaseOrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(order => order.Amount).HasPrecision(18, 2);
        builder.Property(order => order.Status).HasMaxLength(50).IsRequired();
        builder.HasIndex(order => order.PurchaseOrderNumber).IsUnique();
    }
}

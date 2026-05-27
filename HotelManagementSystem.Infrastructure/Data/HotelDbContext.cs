using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Infrastructure.Data;

public sealed class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<UserMenuPermission> UserMenuPermissions => Set<UserMenuPermission>();
    public DbSet<BusinessDay> BusinessDays => Set<BusinessDay>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<BedType> BedTypes => Set<BedType>();
    public DbSet<Nationality> Nationalities => Set<Nationality>();
    public DbSet<IdProofType> IdProofTypes => Set<IdProofType>();
    public DbSet<GstTaxSetting> GstTaxSettings => Set<GstTaxSetting>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingGuest> BookingGuests => Set<BookingGuest>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<CheckOut> CheckOuts => Set<CheckOut>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLineItem> InvoiceLineItems => Set<InvoiceLineItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<InventoryCategory> InventoryCategories => Set<InventoryCategory>();
    public DbSet<InventorySupplier> InventorySuppliers => Set<InventorySupplier>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<InventoryPurchaseOrder> InventoryPurchaseOrders => Set<InventoryPurchaseOrder>();
    public DbSet<ApplicationSetting> ApplicationSettings => Set<ApplicationSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HotelDbContext).Assembly);
    }

    public override int SaveChanges()
    {
        AddAuditEntries();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AddAuditEntries();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void AddAuditEntries()
    {
        var entries = ChangeTracker.Entries()
            .Where(entry => entry.Entity is not AuditLog &&
                            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            AuditLogs.Add(new AuditLog
            {
                Action = entry.State.ToString(),
                EntityName = entry.Metadata.ClrType.Name,
                EntityId = entry.Properties.FirstOrDefault(property => property.Metadata.Name == "Id")?.CurrentValue as int?,
                UserName = "System",
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}

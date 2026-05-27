using HotelManagementSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelManagementSystem.Infrastructure.Configurations;

public sealed class BedTypeConfiguration : IEntityTypeConfiguration<BedType>
{
    public void Configure(EntityTypeBuilder<BedType> builder)
    {
        builder.Property(item => item.Name).HasMaxLength(80).IsRequired();
        builder.HasIndex(item => item.Name).IsUnique();
    }
}

public sealed class NationalityConfiguration : IEntityTypeConfiguration<Nationality>
{
    public void Configure(EntityTypeBuilder<Nationality> builder)
    {
        builder.Property(item => item.Name).HasMaxLength(80).IsRequired();
        builder.HasIndex(item => item.Name).IsUnique();
    }
}

public sealed class IdProofTypeConfiguration : IEntityTypeConfiguration<IdProofType>
{
    public void Configure(EntityTypeBuilder<IdProofType> builder)
    {
        builder.Property(item => item.Name).HasMaxLength(80).IsRequired();
        builder.HasIndex(item => item.Name).IsUnique();
    }
}

public sealed class GstTaxSettingConfiguration : IEntityTypeConfiguration<GstTaxSetting>
{
    public void Configure(EntityTypeBuilder<GstTaxSetting> builder)
    {
        builder.Property(item => item.Name).HasMaxLength(80).IsRequired();
        builder.Property(item => item.ValueType).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Value).HasPrecision(18, 2);
        builder.HasIndex(item => item.Name).IsUnique();
    }
}

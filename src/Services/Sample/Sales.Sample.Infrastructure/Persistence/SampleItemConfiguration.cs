using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Sample.Domain;

namespace Sales.Sample.Infrastructure.Persistence;

internal sealed class SampleItemConfiguration : IEntityTypeConfiguration<SampleItem>
{
    public void Configure(EntityTypeBuilder<SampleItem> builder)
    {
        builder.ToTable("SampleItems");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Name).IsRequired().HasMaxLength(SampleItem.NameMaxLength);
        builder.Property(e => e.Price).HasPrecision(18, 2);
        builder.Property(e => e.CreatedOn).IsRequired();

        // Los eventos de dominio no se guardan.
        builder.Ignore(e => e.DomainEvents);
    }
}

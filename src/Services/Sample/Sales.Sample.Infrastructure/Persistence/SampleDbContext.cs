using MassTransit;
using Microsoft.EntityFrameworkCore;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.BuildingBlocks.Infrastructure.Persistence;
using Sales.Sample.Domain;

namespace Sales.Sample.Infrastructure.Persistence;

/// <summary>Contexto de escritura del servicio (SQL Server). Incluye las tablas de outbox e inbox de MassTransit.</summary>
public class SampleDbContext : TenantDbContext
{
    public SampleDbContext(DbContextOptions<SampleDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    // Permite que SampleReadDbContext reutilice el mismo modelo con sus propias opciones.
    protected SampleDbContext(DbContextOptions options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    public DbSet<SampleItem> Items => Set<SampleItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SampleDbContext).Assembly);

        // Tablas de MassTransit: outbox (publicación fiable) e inbox (idempotencia).
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();

        // Debe ir al final: aplica el filtro por tenant a las entidades ya configuradas.
        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>
/// Contexto de solo lectura. Usa <c>ReadConnection</c> (réplica de lectura) y, si no está configurada,
/// <c>WriteConnection</c>. Permite dirigir las lecturas a una réplica sin cambiar la lógica de negocio.
/// </summary>
public sealed class SampleReadDbContext(DbContextOptions<SampleReadDbContext> options, ITenantContext tenantContext)
    : SampleDbContext(options, tenantContext)
{
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("SampleReadDbContext es de solo lectura.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("SampleReadDbContext es de solo lectura.");
}

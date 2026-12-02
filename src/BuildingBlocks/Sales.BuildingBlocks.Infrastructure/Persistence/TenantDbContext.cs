using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.BuildingBlocks.Domain;

namespace Sales.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Contexto base multi-tenant. Aplica un filtro global por <c>TenantId</c> a toda entidad que
/// implemente <see cref="ITenantEntity"/>, asigna el tenant al insertar y rechaza cambiarlo.
/// Las clases derivadas deben llamar a <c>base.OnModelCreating</c> DESPUÉS de configurar sus entidades.
/// </summary>
public abstract class TenantDbContext(DbContextOptions options, ITenantContext tenantContext) : DbContext(options)
{
    private static readonly MethodInfo ApplyFilterMethod =
        typeof(TenantDbContext).GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

    /// <summary>Tenant actual. EF lo evalúa en cada consulta porque lee la propiedad del contexto.</summary>
    protected Guid CurrentTenantId => tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType is null && typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                ApplyFilterMethod.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
            }
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<TEntity>().HasIndex(e => e.TenantId);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenant();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnforceTenant();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceTenant()
    {
        var entries = ChangeTracker.Entries<ITenantEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        if (entries.Count == 0)
        {
            return;
        }

        var tenantId = tenantContext.TenantId;

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.TenantId != Guid.Empty && entry.Entity.TenantId != tenantId)
                    {
                        throw new InvalidOperationException(
                            $"No se puede crear una entidad {entry.Metadata.ClrType.Name} para otro tenant.");
                    }

                    entry.Entity.TenantId = tenantId;
                    break;

                case EntityState.Modified or EntityState.Deleted:
                    if (entry.Property(nameof(ITenantEntity.TenantId)).OriginalValue is Guid original
                        && original != tenantId)
                    {
                        throw new InvalidOperationException(
                            $"No se puede modificar una entidad {entry.Metadata.ClrType.Name} de otro tenant.");
                    }

                    if (entry.Entity.TenantId != tenantId)
                    {
                        throw new InvalidOperationException(
                            $"No se puede cambiar el tenant de una entidad {entry.Metadata.ClrType.Name}.");
                    }

                    break;
            }
        }
    }
}

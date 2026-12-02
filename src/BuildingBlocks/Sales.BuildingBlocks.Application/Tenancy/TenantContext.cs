namespace Sales.BuildingBlocks.Application.Tenancy;

/// <summary>Tenant de la operación en curso (petición HTTP o mensaje).</summary>
public interface ITenantContext
{
    /// <summary>Indica si ya se resolvió el tenant.</summary>
    bool HasTenant { get; }

    /// <summary>
    /// Identificador del tenant actual.
    /// Lanza <see cref="TenantNotResolvedException"/> si no se resolvió (falla cerrada).
    /// </summary>
    Guid TenantId { get; }
}

/// <summary>Permite fijar el tenant. Lo usan el middleware HTTP y el filtro de mensajes.</summary>
public interface ITenantContextSetter
{
    void Set(Guid tenantId);
}

public sealed class TenantNotResolvedException()
    : InvalidOperationException("No se resolvió el tenant de la operación actual.");

/// <summary>Implementación con alcance (scoped) por petición o por mensaje.</summary>
public sealed class TenantContext : ITenantContext, ITenantContextSetter
{
    private Guid? _tenantId;

    public bool HasTenant => _tenantId.HasValue;

    public Guid TenantId => _tenantId ?? throw new TenantNotResolvedException();

    public void Set(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de tenant no puede ser vacío.", nameof(tenantId));
        }

        _tenantId = tenantId;
    }
}

namespace Sales.BuildingBlocks.Application.Tenancy;

/// <summary>Identificador de correlación de la operación en curso.</summary>
public interface ICorrelationContext
{
    string CorrelationId { get; }
}

public interface ICorrelationContextSetter
{
    void Set(string correlationId);
}

/// <summary>Implementación con alcance (scoped). Si no se fijó, genera un valor nuevo.</summary>
public sealed class CorrelationContext : ICorrelationContext, ICorrelationContextSetter
{
    private string _correlationId = Guid.NewGuid().ToString("N");

    public string CorrelationId => _correlationId;

    public void Set(string correlationId)
    {
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            _correlationId = correlationId;
        }
    }
}

/// <summary>Nombres de las cabeceras HTTP y de mensajes usadas por la plataforma.</summary>
public static class HeaderNames
{
    public const string TenantId = "X-Tenant-Id";
    public const string CorrelationId = "X-Correlation-Id";
}

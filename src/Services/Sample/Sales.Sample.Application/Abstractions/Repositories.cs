using Sales.Sample.Domain;

namespace Sales.Sample.Application.Abstractions;

/// <summary>Escritura de ítems en SQL Server.</summary>
public interface ISampleItemWriteRepository
{
    void Add(SampleItem item);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Lectura de ítems desde el modelo de lectura (MongoDB).</summary>
public interface ISampleItemReadRepository
{
    Task<IReadOnlyList<SampleItemReadModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task UpsertAsync(SampleItemReadModel document, CancellationToken cancellationToken = default);
}

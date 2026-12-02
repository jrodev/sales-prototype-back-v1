using Sales.Sample.Application.Abstractions;
using Sales.Sample.Domain;

namespace Sales.Sample.Infrastructure.Persistence;

internal sealed class SampleItemWriteRepository(SampleDbContext dbContext) : ISampleItemWriteRepository
{
    public void Add(SampleItem item) => dbContext.Items.Add(item);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}

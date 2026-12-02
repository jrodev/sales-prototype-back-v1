using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Sales.BuildingBlocks.Application.Tenancy;

namespace Sales.Sample.Infrastructure.Persistence;

/// <summary>
/// Solo para las herramientas de EF Core (<c>dotnet ef migrations add</c>). No se conecta a ninguna base de datos:
/// la cadena es ficticia porque crear migraciones no la necesita.
/// </summary>
internal sealed class SampleDbContextFactory : IDesignTimeDbContextFactory<SampleDbContext>
{
    public SampleDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SampleDbContext>()
            .UseSqlServer("Server=design-time;Database=SalesSample;")
            .Options;

        return new SampleDbContext(options, new TenantContext());
    }
}

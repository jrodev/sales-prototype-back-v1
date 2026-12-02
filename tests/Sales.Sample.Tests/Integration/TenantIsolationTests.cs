using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.Sample.Application.Abstractions;
using Sales.Sample.Domain;
using Sales.Sample.Infrastructure.Mongo;

namespace Sales.Sample.Tests.Integration;

/// <summary>
/// Requisito 1.4.7.6: un tenant no puede leer ni modificar datos de otro, ni en SQL Server ni en MongoDB.
/// Cada prueba usa tenants nuevos, para no depender del orden ni de datos de otras pruebas.
/// </summary>
[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class TenantIsolationTests(SampleInfrastructureFixture fixture) : IAsyncLifetime
{
    private const string Database = "SalesSampleIsolation";
    private const string MongoDatabaseName = "salessample_isolation";

    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        // Sin tenant: las migraciones no evalúan los filtros por tenant.
        await using var db = fixture.CreateDbContext(Database, tenantId: null);
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // ---------------------------------------------------------------- SQL Server

    [Fact]
    public async Task Sql_un_tenant_no_ve_los_registros_de_otro()
    {
        var itemId = await CreateSqlItemAsync(_tenantA, "Solo del tenant A");

        await using (var dbA = fixture.CreateDbContext(Database, _tenantA))
        {
            Assert.Contains(await dbA.Items.ToListAsync(), i => i.Id == itemId);
        }

        await using (var dbB = fixture.CreateDbContext(Database, _tenantB))
        {
            Assert.DoesNotContain(await dbB.Items.ToListAsync(), i => i.Id == itemId);
            Assert.Null(await dbB.Items.FirstOrDefaultAsync(i => i.Id == itemId));
        }
    }

    [Fact]
    public async Task Sql_el_contexto_de_lectura_tambien_filtra_por_tenant()
    {
        var itemId = await CreateSqlItemAsync(_tenantA, "Leído desde la réplica");

        await using var readA = fixture.CreateReadDbContext(Database, _tenantA);
        await using var readB = fixture.CreateReadDbContext(Database, _tenantB);

        Assert.NotNull(await readA.Items.FirstOrDefaultAsync(i => i.Id == itemId));
        Assert.Null(await readB.Items.FirstOrDefaultAsync(i => i.Id == itemId));
    }

    [Fact]
    public async Task Sql_un_tenant_no_puede_modificar_un_registro_de_otro()
    {
        var itemId = await CreateSqlItemAsync(_tenantA, "Original");

        await using (var dbB = fixture.CreateDbContext(Database, _tenantB))
        {
            // Se salta el filtro a propósito para simular un error de programación.
            var foreign = await dbB.Items.IgnoreQueryFilters().SingleAsync(i => i.Id == itemId);
            dbB.Entry(foreign).Property(nameof(SampleItem.Name)).CurrentValue = "Modificado por B";

            await Assert.ThrowsAsync<InvalidOperationException>(() => dbB.SaveChangesAsync());
        }

        await using var dbA = fixture.CreateDbContext(Database, _tenantA);
        Assert.Equal("Original", (await dbA.Items.SingleAsync(i => i.Id == itemId)).Name);
    }

    [Fact]
    public async Task Sql_un_tenant_no_puede_borrar_un_registro_de_otro()
    {
        var itemId = await CreateSqlItemAsync(_tenantA, "No borrar");

        await using (var dbB = fixture.CreateDbContext(Database, _tenantB))
        {
            var foreign = await dbB.Items.IgnoreQueryFilters().SingleAsync(i => i.Id == itemId);
            dbB.Items.Remove(foreign);

            await Assert.ThrowsAsync<InvalidOperationException>(() => dbB.SaveChangesAsync());
        }

        await using var dbA = fixture.CreateDbContext(Database, _tenantA);
        Assert.NotNull(await dbA.Items.FirstOrDefaultAsync(i => i.Id == itemId));
    }

    [Fact]
    public async Task Sql_no_se_puede_crear_un_registro_para_otro_tenant()
    {
        await using var dbB = fixture.CreateDbContext(Database, _tenantB);
        var item = SampleItem.Create("Intento de crear en A", 1m);
        item.TenantId = _tenantA;
        dbB.Items.Add(item);

        await Assert.ThrowsAsync<InvalidOperationException>(() => dbB.SaveChangesAsync());
    }

    [Fact]
    public async Task Sql_el_tenant_se_asigna_automaticamente_al_guardar()
    {
        var itemId = await CreateSqlItemAsync(_tenantA, "Sin tenant explícito");

        await using var db = fixture.CreateDbContext(Database, tenantId: null);
        var stored = await db.Items.IgnoreQueryFilters().SingleAsync(i => i.Id == itemId);
        Assert.Equal(_tenantA, stored.TenantId);
    }

    [Fact]
    public async Task Sql_sin_tenant_resuelto_la_consulta_falla_en_vez_de_devolver_todo()
    {
        await using var db = fixture.CreateDbContext(Database, tenantId: null);

        // EF Core puede envolver la excepción al evaluar el parámetro del filtro; se busca en la cadena interna.
        var ex = await Assert.ThrowsAnyAsync<InvalidOperationException>(() => db.Items.ToListAsync());
        Assert.True(
            ex is TenantNotResolvedException || ex.InnerException is TenantNotResolvedException,
            $"Se esperaba TenantNotResolvedException y se obtuvo {ex.GetType().Name}: {ex.Message}");
    }

    // ---------------------------------------------------------------- MongoDB

    [Fact]
    public async Task Mongo_un_tenant_no_ve_los_documentos_de_otro()
    {
        var id = Guid.NewGuid();
        await MongoRepository(_tenantA).UpsertAsync(NewDocument(id, "Documento de A"));

        Assert.Contains(await MongoRepository(_tenantA).GetAllAsync(), d => d.Id == id);
        Assert.DoesNotContain(await MongoRepository(_tenantB).GetAllAsync(), d => d.Id == id);
        Assert.Null(await MongoRepository(_tenantB).GetByIdAsync(id));
    }

    [Fact]
    public async Task Mongo_un_tenant_no_puede_sobrescribir_el_documento_de_otro()
    {
        var id = Guid.NewGuid();
        await MongoRepository(_tenantA).UpsertAsync(NewDocument(id, "Original de A"));

        // El filtro de B no encuentra el documento y el upsert intenta insertar el mismo _id: MongoDB lo rechaza.
        await Assert.ThrowsAsync<MongoWriteException>(
            () => MongoRepository(_tenantB).UpsertAsync(NewDocument(id, "Sobrescrito por B")));

        var stored = await MongoRepository(_tenantA).GetByIdAsync(id);
        Assert.NotNull(stored);
        Assert.Equal("Original de A", stored.Name);
        Assert.Equal(_tenantA, stored.TenantId);
    }

    [Fact]
    public async Task Mongo_un_tenant_no_puede_borrar_el_documento_de_otro()
    {
        var id = Guid.NewGuid();
        await MongoRepository(_tenantA).UpsertAsync(NewDocument(id, "No borrar"));

        Assert.False(await MongoRepository(_tenantB).DeleteAsync(id));
        Assert.NotNull(await MongoRepository(_tenantA).GetByIdAsync(id));
    }

    [Fact]
    public async Task Mongo_el_upsert_asigna_el_tenant_actual_aunque_el_documento_traiga_otro()
    {
        var id = Guid.NewGuid();
        var document = NewDocument(id, "Con tenant ajeno");
        document.TenantId = _tenantB;

        await MongoRepository(_tenantA).UpsertAsync(document);

        Assert.Equal(_tenantA, (await MongoRepository(_tenantA).GetByIdAsync(id))?.TenantId);
        Assert.Null(await MongoRepository(_tenantB).GetByIdAsync(id));
    }

    // ---------------------------------------------------------------- Ayudas

    private async Task<Guid> CreateSqlItemAsync(Guid tenantId, string name)
    {
        await using var db = fixture.CreateDbContext(Database, tenantId);
        var item = SampleItem.Create(name, 10m);
        db.Items.Add(item);
        await db.SaveChangesAsync();
        return item.Id;
    }

    private SampleItemReadRepository MongoRepository(Guid tenantId)
    {
        var tenant = new TenantContext();
        tenant.Set(tenantId);
        return new SampleItemReadRepository(fixture.MongoDatabase(MongoDatabaseName), tenant);
    }

    private static SampleItemReadModel NewDocument(Guid id, string name) =>
        new() { Id = id, Name = name, Price = 10m, CreatedOn = DateTimeOffset.UtcNow };
}

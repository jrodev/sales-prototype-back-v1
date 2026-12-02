using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Driver;
using Sales.Sample.Application.Items;
using Sales.Sample.Infrastructure.Mongo;

namespace Sales.Sample.Tests.Integration;

/// <summary>
/// Requisito 1.4.3.6: flujo completo con la API real en memoria y la infraestructura en contenedores.
/// POST (comando, SQL Server + outbox) → RabbitMQ → consumidor → MongoDB → GET (consulta con caché en Redis).
/// </summary>
[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CqrsFlowTests(SampleInfrastructureFixture fixture) : IAsyncLifetime
{
    private const string Database = SampleInfrastructureFixture.FlowDatabase;
    private const string MongoDatabaseName = SampleInfrastructureFixture.FlowMongoDatabase;
    private static readonly TimeSpan EventualConsistencyTimeout = TimeSpan.FromSeconds(30);

    private HttpClient _client = null!;

    // La API se levanta una sola vez para toda la colección (ver SampleInfrastructureFixture.GetApiClientAsync).
    public async Task InitializeAsync() => _client = await fixture.GetApiClientAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task El_item_creado_llega_al_modelo_de_lectura_y_solo_lo_ve_su_tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var name = $"Producto {Guid.NewGuid():N}";

        // 1. Comando
        using var post = Request(HttpMethod.Post, tenantA);
        post.Content = JsonContent.Create(new { name, price = 42.50m });
        using var created = await _client.SendAsync(post);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;

        // 2. Consulta: el ítem aparece cuando el consumidor procesa el evento (consistencia eventual)
        var item = await WaitForItemAsync(tenantA, id);
        Assert.NotNull(item);
        Assert.Equal(name, item.Name);
        Assert.Equal(42.50m, item.Price);

        // 3. Otro tenant no lo ve
        Assert.DoesNotContain(await GetItemsAsync(tenantB), i => i.Id == id);

        // 4. Escritura en SQL Server con el tenant correcto y outbox vacío
        await using (var db = fixture.CreateDbContext(Database, tenantA))
        {
            var row = await db.Items.SingleAsync(i => i.Id == id);
            Assert.Equal(tenantA, row.TenantId);
        }

        Assert.Equal(0, await CountPendingOutboxMessagesAsync());

        // 5. Documento en MongoDB con el tenant correcto
        var collection = fixture.MongoDatabase(MongoDatabaseName)
            .GetCollection<BsonDocument>(SampleItemReadRepository.ItemsCollectionName);
        var document = await collection.Find(new BsonDocument("_id", new BsonBinaryData(id, GuidRepresentation.Standard))).SingleAsync();
        Assert.Equal(tenantA, document["TenantId"].AsGuid);
    }

    [Fact]
    public async Task Una_peticion_sin_tenant_se_rechaza_con_400()
    {
        using var response = await _client.GetAsync("/api/sample/items");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Un_comando_invalido_se_rechaza_con_400_y_no_genera_evento()
    {
        var tenant = Guid.NewGuid();
        using var post = Request(HttpMethod.Post, tenant);
        post.Content = JsonContent.Create(new { name = "", price = -5m });

        using var response = await _client.SendAsync(post);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Name", body);
        Assert.Contains("Price", body);
        await using var db = fixture.CreateDbContext(Database, tenant);
        Assert.Empty(await db.Items.ToListAsync());
    }

    // ---------------------------------------------------------------- Ayudas

    private static HttpRequestMessage Request(HttpMethod method, Guid tenantId)
    {
        var request = new HttpRequestMessage(method, "/api/sample/items");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        return request;
    }

    private async Task<IReadOnlyList<SampleItemDto>> GetItemsAsync(Guid tenantId)
    {
        using var request = Request(HttpMethod.Get, tenantId);
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<SampleItemDto>>())!;
    }

    private async Task<SampleItemDto?> WaitForItemAsync(Guid tenantId, Guid id)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < EventualConsistencyTimeout)
        {
            var match = (await GetItemsAsync(tenantId)).FirstOrDefault(i => i.Id == id);
            if (match is not null)
            {
                return match;
            }

            await Task.Delay(250);
        }

        return null;
    }

    private async Task<int> CountPendingOutboxMessagesAsync()
    {
        // El outbox se vacía poco después de publicar; se espera un poco antes de concluir.
        await using var db = fixture.CreateDbContext(Database, tenantId: null);
        var stopwatch = Stopwatch.StartNew();
        int pending;
        do
        {
            pending = await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM dbo.OutboxMessage").SingleAsync();
            if (pending == 0)
            {
                break;
            }

            await Task.Delay(250);
        }
        while (stopwatch.Elapsed < TimeSpan.FromSeconds(10));

        return pending;
    }

    private sealed record CreatedResponse(Guid Id);
}

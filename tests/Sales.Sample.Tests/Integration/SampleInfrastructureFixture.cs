using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.BuildingBlocks.Infrastructure.Mongo;
using Sales.Sample.Infrastructure.Persistence;
using Testcontainers.MongoDb;
using Testcontainers.MsSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace Sales.Sample.Tests.Integration;

/// <summary>
/// Levanta una sola vez, para todas las pruebas de integración, SQL Server, MongoDB, RabbitMQ y Redis
/// en contenedores efímeros con puertos aleatorios. Usa las mismas versiones de imagen que infra/.env
/// para reutilizar las imágenes ya descargadas.
/// </summary>
public sealed class SampleInfrastructureFixture : IAsyncLifetime
{
    public const string RabbitUser = "sales";
    public const string RabbitPassword = "sales-test-1";

    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private readonly MongoDbContainer _mongo = new MongoDbBuilder("mongo:8.0")
        .Build();

    private readonly RabbitMqContainer _rabbit = new RabbitMqBuilder("rabbitmq:4.2-management")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:7.4-alpine")
        .Build();

    /// <summary>Base de datos SQL y Mongo que usa la API en memoria de las pruebas del flujo.</summary>
    public const string FlowDatabase = "SalesSampleFlow";
    public const string FlowMongoDatabase = "salessample_flow";

    private readonly SemaphoreSlim _apiLock = new(1, 1);
    private readonly Dictionary<string, string> _apiSettings = [];
    private WebApplicationFactory<Program>? _apiFactory;
    private HttpClient? _apiClient;

    public string MongoConnectionString => _mongo.GetConnectionString();

    public string RedisConnectionString => _redis.GetConnectionString() + ",abortConnect=false";

    public string RabbitHost => _rabbit.Hostname;

    public ushort RabbitPort => _rabbit.GetMappedPublicPort(5672);

    /// <summary>Cadena de SQL Server apuntando a una base de datos concreta.</summary>
    public string SqlConnectionString(string database) =>
        new SqlConnectionStringBuilder(_sql.GetConnectionString()) { InitialCatalog = database }.ConnectionString;

    public async Task InitializeAsync()
    {
        MongoServiceCollectionExtensions.RegisterSerializers();
        await Task.WhenAll(_sql.StartAsync(), _mongo.StartAsync(), _rabbit.StartAsync(), _redis.StartAsync());
    }

    /// <summary>
    /// Devuelve un cliente de la API real de Sample, levantada UNA sola vez para toda la colección.
    /// Si cada prueba creara su propia API, cada una tendría su bus de MassTransit consumiendo la misma cola:
    /// RabbitMQ repartiría los eventos entre ellas, y un host ya descartado los rechazaría.
    /// </summary>
    public async Task<HttpClient> GetApiClientAsync()
    {
        await _apiLock.WaitAsync();
        try
        {
            if (_apiClient is not null)
            {
                return _apiClient;
            }

            // Variables de entorno: tienen precedencia sobre appsettings.json y están disponibles cuando
            // Program.cs registra los servicios. Se eliminan al terminar la colección.
            _apiSettings["ApplyMigrationsOnStartup"] = "true";
            _apiSettings["ConnectionStrings__WriteConnection"] = SqlConnectionString(FlowDatabase);
            _apiSettings["ConnectionStrings__Mongo"] = MongoConnectionString;
            _apiSettings["ConnectionStrings__Redis"] = RedisConnectionString;
            _apiSettings["Mongo__Database"] = FlowMongoDatabase;
            _apiSettings["RabbitMq__Host"] = RabbitHost;
            _apiSettings["RabbitMq__Port"] = RabbitPort.ToString();
            _apiSettings["RabbitMq__Username"] = RabbitUser;
            _apiSettings["RabbitMq__Password"] = RabbitPassword;
            foreach (var (key, value) in _apiSettings)
            {
                Environment.SetEnvironmentVariable(key, value);
            }

            _apiFactory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
            _apiClient = _apiFactory.CreateClient();
            return _apiClient;
        }
        finally
        {
            _apiLock.Release();
        }
    }

    public async Task DisposeAsync()
    {
        _apiClient?.Dispose();
        if (_apiFactory is not null)
        {
            await _apiFactory.DisposeAsync();
        }

        foreach (var key in _apiSettings.Keys)
        {
            Environment.SetEnvironmentVariable(key, null);
        }

        _apiLock.Dispose();

        await Task.WhenAll(
            _sql.DisposeAsync().AsTask(),
            _mongo.DisposeAsync().AsTask(),
            _rabbit.DisposeAsync().AsTask(),
            _redis.DisposeAsync().AsTask());
    }

    /// <summary>Crea un contexto de escritura para el tenant indicado (o sin tenant si es null).</summary>
    public SampleDbContext CreateDbContext(string database, Guid? tenantId)
    {
        var tenant = new TenantContext();
        if (tenantId is { } id)
        {
            tenant.Set(id);
        }

        var options = new DbContextOptionsBuilder<SampleDbContext>()
            .UseSqlServer(SqlConnectionString(database))
            .Options;
        return new SampleDbContext(options, tenant);
    }

    /// <summary>Crea un contexto de solo lectura (el que apuntaría a la réplica) para el tenant indicado.</summary>
    public SampleReadDbContext CreateReadDbContext(string database, Guid tenantId)
    {
        var tenant = new TenantContext();
        tenant.Set(tenantId);
        var options = new DbContextOptionsBuilder<SampleReadDbContext>()
            .UseSqlServer(SqlConnectionString(database))
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;
        return new SampleReadDbContext(options, tenant);
    }

    public IMongoDatabase MongoDatabase(string name) => new MongoClient(MongoConnectionString).GetDatabase(name);
}

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<SampleInfrastructureFixture>
{
    public const string Name = "Integracion";
}

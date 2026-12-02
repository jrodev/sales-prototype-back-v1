using System.Reflection;
using NetArchTest.Rules;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.BuildingBlocks.Domain;
using Sales.BuildingBlocks.Infrastructure.Persistence;
using Sales.BuildingBlocks.Web;

namespace Sales.BuildingBlocks.Tests.Architecture;

/// <summary>
/// Requisito 1.4.1.3: las dependencias entre capas van hacia el interior.
/// Domain no depende de nada; Application solo de Domain; Infrastructure y Web no dependen entre sí.
/// </summary>
public sealed class BuildingBlocksLayerTests
{
    private static readonly Assembly Domain = typeof(Entity).Assembly;
    private static readonly Assembly Application = typeof(ITenantContext).Assembly;
    private static readonly Assembly Infrastructure = typeof(TenantDbContext).Assembly;
    private static readonly Assembly Web = typeof(WebBuildingBlocksExtensions).Assembly;

    [Fact]
    public void Domain_no_depende_de_otras_capas_ni_de_librerias_tecnicas()
    {
        AssertNoDependency(Domain, [.. LayerRules.OuterBuildingBlocks, .. LayerRules.TechnicalLibraries, .. LayerRules.MediatorAndValidation]);
    }

    [Fact]
    public void Application_no_depende_de_Infrastructure_ni_de_Web_ni_de_almacenes()
    {
        AssertNoDependency(Application, [
            "Sales.BuildingBlocks.Infrastructure",
            "Sales.BuildingBlocks.Web",
            .. LayerRules.TechnicalLibraries,
        ]);
    }

    [Fact]
    public void Infrastructure_no_depende_de_Web()
    {
        AssertNoDependency(Infrastructure, ["Sales.BuildingBlocks.Web", "Microsoft.AspNetCore"]);
    }

    [Fact]
    public void Web_no_depende_de_Infrastructure()
    {
        AssertNoDependency(Web, ["Sales.BuildingBlocks.Infrastructure", "Microsoft.EntityFrameworkCore", "MassTransit"]);
    }

    private static void AssertNoDependency(Assembly assembly, IEnumerable<string> forbidden)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny([.. forbidden])
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"{assembly.GetName().Name} tiene dependencias prohibidas en: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}

/// <summary>Listas de espacios de nombres reutilizadas por las pruebas de arquitectura.</summary>
internal static class LayerRules
{
    /// <summary>Librerías que solo pueden aparecer en Infrastructure o Web.</summary>
    public static readonly string[] TechnicalLibraries =
    [
        "Microsoft.EntityFrameworkCore",
        "MongoDB",
        "MassTransit",
        "StackExchange.Redis",
        "Microsoft.AspNetCore",
        "Serilog",
        "OpenTelemetry",
    ];

    /// <summary>Librerías de la capa de aplicación que el dominio no debe usar.</summary>
    public static readonly string[] MediatorAndValidation = ["MediatR", "FluentValidation"];

    /// <summary>Capas exteriores al dominio dentro de los BuildingBlocks.</summary>
    public static readonly string[] OuterBuildingBlocks =
    [
        "Sales.BuildingBlocks.Application",
        "Sales.BuildingBlocks.Infrastructure",
        "Sales.BuildingBlocks.Web",
    ];
}

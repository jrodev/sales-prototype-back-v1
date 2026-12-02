using System.Reflection;
using NetArchTest.Rules;
using Sales.Sample.Application;
using Sales.Sample.Contracts;
using Sales.Sample.Domain;
using Sales.Sample.Infrastructure;

namespace Sales.Sample.Tests.Architecture;

/// <summary>
/// Requisito 1.4.1.3 aplicado al servicio plantilla: Domain → nada; Application → Domain y Contracts;
/// Infrastructure no conoce la API; Contracts no depende de ningún otro proyecto del servicio.
/// </summary>
[Trait("Category", "Architecture")]
public sealed class SampleLayerTests
{
    private static readonly Assembly Domain = typeof(SampleItem).Assembly;
    private static readonly Assembly Contracts = typeof(SampleItemCreated).Assembly;
    private static readonly Assembly Application = typeof(SampleApplicationMarker).Assembly;
    private static readonly Assembly Infrastructure = typeof(SampleInfrastructureExtensions).Assembly;

    private static readonly string[] TechnicalLibraries =
    [
        "Microsoft.EntityFrameworkCore",
        "MongoDB",
        "MassTransit",
        "StackExchange.Redis",
        "Microsoft.AspNetCore",
    ];

    [Fact]
    public void Domain_solo_depende_del_dominio_compartido()
    {
        AssertNoDependency(Domain, [
            "Sales.Sample.Application",
            "Sales.Sample.Infrastructure",
            "Sales.Sample.Api",
            "Sales.Sample.Contracts",
            "Sales.BuildingBlocks.Application",
            "Sales.BuildingBlocks.Infrastructure",
            "Sales.BuildingBlocks.Web",
            "MediatR",
            "FluentValidation",
            .. TechnicalLibraries,
        ]);
    }

    [Fact]
    public void Contracts_no_depende_de_ningun_otro_proyecto()
    {
        AssertNoDependency(Contracts, [
            "Sales.Sample.Domain",
            "Sales.Sample.Application",
            "Sales.Sample.Infrastructure",
            "Sales.Sample.Api",
            "Sales.BuildingBlocks",
            "MediatR",
            .. TechnicalLibraries,
        ]);
    }

    [Fact]
    public void Application_no_depende_de_Infrastructure_ni_de_la_Api_ni_de_almacenes()
    {
        AssertNoDependency(Application, [
            "Sales.Sample.Infrastructure",
            "Sales.Sample.Api",
            "Sales.BuildingBlocks.Infrastructure",
            "Sales.BuildingBlocks.Web",
            .. TechnicalLibraries,
        ]);
    }

    [Fact]
    public void Infrastructure_no_depende_de_la_Api()
    {
        AssertNoDependency(Infrastructure, ["Sales.Sample.Api", "Sales.BuildingBlocks.Web", "Microsoft.AspNetCore"]);
    }

    private static void AssertNoDependency(Assembly assembly, string[] forbidden)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        Assert.True(
            result.IsSuccessful,
            $"{assembly.GetName().Name} tiene dependencias prohibidas en: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}

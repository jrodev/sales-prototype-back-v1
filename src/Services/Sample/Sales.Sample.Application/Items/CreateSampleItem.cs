using FluentValidation;
using Sales.BuildingBlocks.Application.Messaging;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.Sample.Application.Abstractions;
using Sales.Sample.Contracts;
using Sales.Sample.Domain;

namespace Sales.Sample.Application.Items;

/// <summary>Comando: crea un ítem. Devuelve su identificador.</summary>
public sealed record CreateSampleItem(string Name, decimal Price) : ICommand<Guid>;

public sealed class CreateSampleItemValidator : AbstractValidator<CreateSampleItem>
{
    public CreateSampleItemValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(SampleItem.NameMaxLength);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateSampleItemHandler(
    ISampleItemWriteRepository repository,
    IEventBus eventBus,
    ITenantContext tenant) : ICommandHandler<CreateSampleItem, Guid>
{
    public async Task<Guid> Handle(CreateSampleItem command, CancellationToken cancellationToken)
    {
        var item = SampleItem.Create(command.Name, command.Price);
        repository.Add(item);

        // Se publica ANTES de guardar: el outbox guarda el evento junto con el ítem, en la misma transacción.
        await eventBus.PublishAsync(
            new SampleItemCreated(
                EventId: Guid.NewGuid(),
                OccurredOn: item.CreatedOn,
                TenantId: tenant.TenantId,
                ItemId: item.Id,
                Name: item.Name,
                Price: item.Price),
            cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
        return item.Id;
    }
}

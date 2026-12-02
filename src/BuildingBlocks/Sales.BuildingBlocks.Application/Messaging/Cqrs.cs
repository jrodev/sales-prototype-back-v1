using MediatR;

namespace Sales.BuildingBlocks.Application.Messaging;

/// <summary>Comando: modifica el estado y escribe en SQL Server.</summary>
public interface ICommand : IRequest<Unit>;

/// <summary>Comando que devuelve un resultado.</summary>
public interface ICommand<out TResponse> : IRequest<TResponse>;

/// <summary>Consulta: solo lee, desde el modelo de lectura.</summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;

public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, Unit>
    where TCommand : ICommand;

public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>;

public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>;

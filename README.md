# Common.Mediator

A lightweight, high-performance mediator implementation for .NET, providing in-process messaging with support for requests, commands, queries, notifications, and pipeline behaviors.

## Acknowledgment

The API design of this library (interface names and contracts) is inspired by [MediatR](https://github.com/jbogard/MediatR) by Jimmy Bogard. This is an **independent implementation** — no source code was copied from MediatR. The internal implementation uses compiled expression trees for handler dispatch, which differs from MediatR's approach.

This project is licensed under the **Apache License 2.0**. See [LICENSE.md](LICENSE.md) for details.

## Features

- **Request/Response** — send a request and get a typed response via `ISender`
- **Commands & Queries** — CQRS marker interfaces (`ICommand<TResult>`, `IQuery<TResult>`)
- **Void Requests** — fire-and-forget requests returning `Unit`
- **Notifications** — publish to multiple handlers via `IPublisher`
- **Pipeline Behaviors** — middleware pipeline for cross-cutting concerns (logging, validation, etc.)
- **Assembly Scanning** — automatic handler registration from assemblies
- **Zero External Dependencies** — only requires `Microsoft.Extensions.DependencyInjection`

## Installation

```bash
dotnet add package Common.Mediator
```

## Quick Start

### Register services

```csharp
services.AddMediator(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(MyHandler).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
});
```

### Define a request and handler

```csharp
public record GetUserQuery(int Id) : IQuery<UserDto>;

public class GetUserHandler : IRequestHandler<GetUserQuery, UserDto>
{
    public Task<UserDto> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        // handle logic
    }
}
```

### Send a request

```csharp
var user = await sender.Send(new GetUserQuery(42));
```

### Publish a notification

```csharp
public record UserCreated(int UserId) : INotification;

await publisher.Publish(new UserCreated(42));
```

## License

This project is licensed under the **Apache License 2.0**. See [LICENSE.md](LICENSE.md) for details.

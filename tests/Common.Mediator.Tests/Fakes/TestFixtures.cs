using Common.Mediator;

namespace Common.Mediator.Tests.Fakes;

// Requests
public sealed record FakeQuery(string Input) : IQuery<string>;
public sealed record FakeCommand(int Value) : ICommand<int>;
public sealed record FakeVoidRequest(string Data) : IRequest;
public sealed record UnhandledRequest : IRequest<string>;

// Notifications
public sealed record FakeNotification(string Message) : INotification;

// Request Handlers
public sealed class FakeQueryHandler : IRequestHandler<FakeQuery, string>
{
    public Task<string> Handle(FakeQuery request, CancellationToken cancellationToken = default)
        => Task.FromResult($"Echo:{request.Input}");
}

public sealed class FakeCommandHandler : IRequestHandler<FakeCommand, int>
{
    public Task<int> Handle(FakeCommand request, CancellationToken cancellationToken = default)
        => Task.FromResult(request.Value * 2);
}

public sealed class FakeVoidRequestHandler : IRequestHandler<FakeVoidRequest>
{
    public static readonly List<string> Calls = [];

    public Task Handle(FakeVoidRequest request, CancellationToken cancellationToken = default)
    {
        Calls.Add(request.Data);
        return Task.CompletedTask;
    }
}

// CancellationAwareHandler is defined as a nested class in MediatorDispatcherSendTests
// to avoid assembly scan conflicts with FakeQueryHandler

// Notification Handlers
public sealed class FirstNotificationHandler : INotificationHandler<FakeNotification>
{
    public static readonly List<string> Calls = [];

    public Task Handle(FakeNotification notification, CancellationToken cancellationToken = default)
    {
        Calls.Add($"First:{notification.Message}");
        return Task.CompletedTask;
    }
}

public sealed class SecondNotificationHandler : INotificationHandler<FakeNotification>
{
    public static readonly List<string> Calls = [];

    public Task Handle(FakeNotification notification, CancellationToken cancellationToken = default)
    {
        Calls.Add($"Second:{notification.Message}");
        return Task.CompletedTask;
    }
}

public sealed class ThrowingNotificationHandler : INotificationHandler<FakeNotification>
{
    public Task Handle(FakeNotification notification, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("Handler failed");
}

// Pipeline Behaviors
public sealed class LoggingBehavior<TInput, TOutput> : IPipelineBehavior<TInput, TOutput>
{
    public static readonly List<string> Log = [];

    public async Task<TOutput> HandleAsync(TInput input, Func<Task<TOutput>> next, CancellationToken cancellationToken = default)
    {
        Log.Add($"Before:{typeof(TInput).Name}");
        var result = await next();
        Log.Add($"After:{typeof(TInput).Name}");
        return result;
    }
}

public sealed class ValidationBehavior<TInput, TOutput> : IPipelineBehavior<TInput, TOutput>
{
    public static readonly List<string> Log = [];

    public async Task<TOutput> HandleAsync(TInput input, Func<Task<TOutput>> next, CancellationToken cancellationToken = default)
    {
        Log.Add($"Validate:{typeof(TInput).Name}");
        return await next();
    }
}

public sealed class ShortCircuitBehavior : IPipelineBehavior<FakeQuery, string>
{
    public Task<string> HandleAsync(FakeQuery input, Func<Task<string>> next, CancellationToken cancellationToken = default)
        => Task.FromResult("short-circuited");
}

public sealed class ResultModifyingBehavior : IPipelineBehavior<FakeCommand, int>
{
    public async Task<int> HandleAsync(FakeCommand input, Func<Task<int>> next, CancellationToken cancellationToken = default)
    {
        var result = await next();
        return result + 100;
    }
}

// Types for assembly scanning tests
public abstract class AbstractHandler : IRequestHandler<FakeQuery, string>
{
    public abstract Task<string> Handle(FakeQuery request, CancellationToken cancellationToken = default);
}

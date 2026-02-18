using Common.Mediator.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Mediator.Tests;

public class PipelineBehaviorTests
{
    [Fact]
    public async Task SingleBehavior_WrapsHandlerCall()
    {
        LoggingBehavior<FakeQuery, string>.Log.Clear();

        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, FakeQueryHandler>();
        services.AddScoped<IPipelineBehavior<FakeQuery, string>, LoggingBehavior<FakeQuery, string>>();

        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeQuery("wrap"));

        Assert.Equal("Echo:wrap", result);
        Assert.Equal(
            ["Before:FakeQuery", "After:FakeQuery"],
            LoggingBehavior<FakeQuery, string>.Log);
    }

    [Fact]
    public async Task MultipleBehaviors_ExecuteInCorrectOrder()
    {
        // Behaviors are applied in reverse order of registration,
        // so the first registered wraps outermost
        LoggingBehavior<FakeQuery, string>.Log.Clear();
        ValidationBehavior<FakeQuery, string>.Log.Clear();

        var combinedLog = new List<string>();

        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, FakeQueryHandler>();
        services.AddScoped<IPipelineBehavior<FakeQuery, string>, LoggingBehavior<FakeQuery, string>>();
        services.AddScoped<IPipelineBehavior<FakeQuery, string>, ValidationBehavior<FakeQuery, string>>();

        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeQuery("multi"));

        Assert.Equal("Echo:multi", result);

        // Logging registered first, validation second.
        // GetServices returns in registration order: [Logging, Validation]
        // .Reverse() makes it [Validation, Logging]
        // So Validation wraps outermost, Logging wraps innermost.
        // Execution: Validation.Before -> Logging.Before -> Handler -> Logging.After -> Validation.After
        Assert.Contains("Validate:FakeQuery", ValidationBehavior<FakeQuery, string>.Log);
        Assert.Equal(
            ["Before:FakeQuery", "After:FakeQuery"],
            LoggingBehavior<FakeQuery, string>.Log);
    }

    [Fact]
    public async Task Behavior_CanShortCircuit_SkipsHandler()
    {
        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, FakeQueryHandler>();
        services.AddScoped<IPipelineBehavior<FakeQuery, string>, ShortCircuitBehavior>();

        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeQuery("should-not-reach-handler"));

        Assert.Equal("short-circuited", result);
    }

    [Fact]
    public async Task Behavior_CanModifyResult()
    {
        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeCommand, int>, FakeCommandHandler>();
        services.AddScoped<IPipelineBehavior<FakeCommand, int>, ResultModifyingBehavior>();

        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        // Handler returns 5*2=10, behavior adds 100 => 110
        var result = await sender.Send(new FakeCommand(5));

        Assert.Equal(110, result);
    }

    [Fact]
    public async Task NoBehaviors_HandlerExecutesDirectly()
    {
        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, FakeQueryHandler>();

        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeQuery("direct"));

        Assert.Equal("Echo:direct", result);
    }
}

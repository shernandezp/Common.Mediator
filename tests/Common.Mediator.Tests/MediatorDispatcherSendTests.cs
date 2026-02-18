using Common.Mediator.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Mediator.Tests;

public class MediatorDispatcherSendTests
{
    private static ServiceProvider BuildProvider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, FakeQueryHandler>();
        services.AddScoped<IRequestHandler<FakeCommand, int>, FakeCommandHandler>();
        services.AddScoped<IRequestHandler<FakeVoidRequest, Unit>, FakeVoidRequestHandler>();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Send_WithResult_ResolvesHandlerAndReturnsResult()
    {
        using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeQuery("hello"));

        Assert.Equal("Echo:hello", result);
    }

    [Fact]
    public async Task Send_WithDifferentInputs_ReturnsDifferentResults()
    {
        using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        var r1 = await sender.Send(new FakeQuery("a"));
        var r2 = await sender.Send(new FakeQuery("b"));

        Assert.Equal("Echo:a", r1);
        Assert.Equal("Echo:b", r2);
    }

    [Fact]
    public async Task Send_NoHandlerRegistered_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddMediator(_ => { });
        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.Send(new UnhandledRequest()));
    }

    [Fact]
    public async Task Send_CancellationAlreadyCancelled_ThrowsOperationCanceledException()
    {
        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, CancellationAwareQueryHandler>();
        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => sender.Send(new FakeQuery("test"), cts.Token));
    }

    [Fact]
    public async Task Send_CancellationDuringExecution_ThrowsTaskCanceledException()
    {
        var services = new ServiceCollection();
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IRequestHandler<FakeQuery, string>, CancellationAwareQueryHandler>();
        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(1));
        await Task.Delay(10);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sender.Send(new FakeQuery("test"), cts.Token));
    }

    private sealed class CancellationAwareQueryHandler : IRequestHandler<FakeQuery, string>
    {
        public async Task<string> Handle(FakeQuery request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(50, cancellationToken);
            return "done";
        }
    }

    [Fact]
    public async Task Send_VoidRequest_ExecutesHandlerSideEffect()
    {
        FakeVoidRequestHandler.Calls.Clear();

        using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        await sender.Send(new FakeVoidRequest("side-effect"));

        Assert.Single(FakeVoidRequestHandler.Calls);
        Assert.Equal("side-effect", FakeVoidRequestHandler.Calls[0]);
    }

    [Fact]
    public async Task Send_VoidRequest_MultipleCalls_AccumulatesSideEffects()
    {
        FakeVoidRequestHandler.Calls.Clear();

        using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        await sender.Send(new FakeVoidRequest("one"));
        await sender.Send(new FakeVoidRequest("two"));

        Assert.Equal(2, FakeVoidRequestHandler.Calls.Count);
        Assert.Equal("one", FakeVoidRequestHandler.Calls[0]);
        Assert.Equal("two", FakeVoidRequestHandler.Calls[1]);
    }

    [Fact]
    public async Task Send_Command_DispatchesCorrectly()
    {
        using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeCommand(5));

        Assert.Equal(10, result);
    }

    [Fact]
    public async Task Send_Query_DispatchesCorrectly()
    {
        using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new FakeQuery("query-input"));

        Assert.Equal("Echo:query-input", result);
    }
}

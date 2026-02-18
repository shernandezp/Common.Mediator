using Common.Mediator.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Mediator.Tests;

public class MediatorDispatcherPublishTests
{
    [Fact]
    public async Task Publish_MultipleHandlers_AllInvoked()
    {
        FirstNotificationHandler.Calls.Clear();
        SecondNotificationHandler.Calls.Clear();

        var services = new ServiceCollection();
        services.AddScoped<IPublisher, MediatorDispatcher>();
        services.AddScoped<INotificationHandler<FakeNotification>, FirstNotificationHandler>();
        services.AddScoped<INotificationHandler<FakeNotification>, SecondNotificationHandler>();

        using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        await publisher.Publish(new FakeNotification("test"));

        Assert.Single(FirstNotificationHandler.Calls);
        Assert.Single(SecondNotificationHandler.Calls);
        Assert.Equal("First:test", FirstNotificationHandler.Calls[0]);
        Assert.Equal("Second:test", SecondNotificationHandler.Calls[0]);
    }

    [Fact]
    public async Task Publish_HandlersExecuteSequentially_OrderPreserved()
    {
        var callOrder = new List<int>();

        var handler1 = new CallOrderHandler(callOrder, 1);
        var handler2 = new CallOrderHandler(callOrder, 2);
        var handler3 = new CallOrderHandler(callOrder, 3);

        var services = new ServiceCollection();
        services.AddScoped<IPublisher, MediatorDispatcher>();
        services.AddSingleton<INotificationHandler<FakeNotification>>(handler1);
        services.AddSingleton<INotificationHandler<FakeNotification>>(handler2);
        services.AddSingleton<INotificationHandler<FakeNotification>>(handler3);

        using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        await publisher.Publish(new FakeNotification("order-test"));

        Assert.Equal([1, 2, 3], callOrder);
    }

    [Fact]
    public async Task Publish_NoHandlersRegistered_DoesNotThrow()
    {
        var services = new ServiceCollection();
        services.AddScoped<IPublisher, MediatorDispatcher>();

        using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        var ex = await Record.ExceptionAsync(() => publisher.Publish(new FakeNotification("no-handlers")));

        Assert.Null(ex);
    }

    [Fact]
    public async Task Publish_FirstHandlerThrows_SubsequentHandlersDoNotRun()
    {
        SecondNotificationHandler.Calls.Clear();

        var services = new ServiceCollection();
        services.AddScoped<IPublisher, MediatorDispatcher>();
        services.AddScoped<INotificationHandler<FakeNotification>, ThrowingNotificationHandler>();
        services.AddScoped<INotificationHandler<FakeNotification>, SecondNotificationHandler>();

        using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => publisher.Publish(new FakeNotification("fail")));

        Assert.Empty(SecondNotificationHandler.Calls);
    }

    [Fact]
    public async Task Publish_CancellationToken_PassedToHandler()
    {
        CancellationToken? receivedToken = null;
        var handler = new TokenCapturingHandler(ct => receivedToken = ct);

        var services = new ServiceCollection();
        services.AddScoped<IPublisher, MediatorDispatcher>();
        services.AddSingleton<INotificationHandler<FakeNotification>>(handler);

        using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();
        using var cts = new CancellationTokenSource();

        await publisher.Publish(new FakeNotification("token-test"), cts.Token);

        Assert.NotNull(receivedToken);
        Assert.Equal(cts.Token, receivedToken.Value);
    }

    // Helper types for publish tests
    private sealed class CallOrderHandler(List<int> order, int id) : INotificationHandler<FakeNotification>
    {
        public Task Handle(FakeNotification notification, CancellationToken cancellationToken = default)
        {
            order.Add(id);
            return Task.CompletedTask;
        }
    }

    private sealed class TokenCapturingHandler(Action<CancellationToken> capture) : INotificationHandler<FakeNotification>
    {
        public Task Handle(FakeNotification notification, CancellationToken cancellationToken = default)
        {
            capture(cancellationToken);
            return Task.CompletedTask;
        }
    }
}

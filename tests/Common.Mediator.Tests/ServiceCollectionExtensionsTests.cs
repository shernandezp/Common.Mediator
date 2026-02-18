using Common.Mediator.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Mediator.Tests;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddMediator_RegistersISenderAsScoped()
    {
        var services = new ServiceCollection();

        services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FakeQueryHandler).Assembly));

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(ISender));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor!.Lifetime);
        Assert.Equal(typeof(MediatorDispatcher), descriptor.ImplementationType);
    }

    [Fact]
    public void AddMediator_RegistersIPublisherAsScoped()
    {
        var services = new ServiceCollection();

        services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FakeQueryHandler).Assembly));

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IPublisher));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor!.Lifetime);
        Assert.Equal(typeof(MediatorDispatcher), descriptor.ImplementationType);
    }

    [Fact]
    public void AddMediator_RegistersRequestHandlersFromAssembly()
    {
        var services = new ServiceCollection();

        services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FakeQueryHandler).Assembly));

        var queryHandler = services.FirstOrDefault(d =>
            d.ServiceType == typeof(IRequestHandler<FakeQuery, string>) &&
            d.ImplementationType == typeof(FakeQueryHandler));
        Assert.NotNull(queryHandler);
        Assert.Equal(ServiceLifetime.Scoped, queryHandler!.Lifetime);
    }

    [Fact]
    public void AddMediator_RegistersNotificationHandlersFromAssembly()
    {
        var services = new ServiceCollection();

        services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FirstNotificationHandler).Assembly));

        var handlers = services
            .Where(d => d.ServiceType == typeof(INotificationHandler<FakeNotification>))
            .ToList();

        Assert.True(handlers.Count >= 2, "Expected at least 2 notification handlers registered");
    }

    [Fact]
    public void AddMediator_SkipsAbstractTypes()
    {
        var services = new ServiceCollection();

        services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(AbstractHandler).Assembly));

        var abstractRegistration = services.FirstOrDefault(d =>
            d.ImplementationType == typeof(AbstractHandler));
        Assert.Null(abstractRegistration);
    }

    [Fact]
    public void AddMediator_RegistersBehaviors()
    {
        var services = new ServiceCollection();

        services.AddMediator(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(FakeQueryHandler).Assembly);
            cfg.AddBehavior(
                typeof(IPipelineBehavior<FakeQuery, string>),
                typeof(LoggingBehavior<FakeQuery, string>));
        });

        var behaviorReg = services.FirstOrDefault(d =>
            d.ServiceType == typeof(IPipelineBehavior<FakeQuery, string>) &&
            d.ImplementationType == typeof(LoggingBehavior<FakeQuery, string>));
        Assert.NotNull(behaviorReg);
        Assert.Equal(ServiceLifetime.Scoped, behaviorReg!.Lifetime);
    }

    [Fact]
    public void AddMediator_NoAssembly_OnlyRegistersCoreMediatorServices()
    {
        var services = new ServiceCollection();

        services.AddMediator(_ => { });

        // Should still register ISender and IPublisher
        Assert.Contains(services, d => d.ServiceType == typeof(ISender));
        Assert.Contains(services, d => d.ServiceType == typeof(IPublisher));

        // No handlers should be registered
        var handlerRegistrations = services.Where(d =>
            d.ServiceType.IsGenericType &&
            (d.ServiceType.GetGenericTypeDefinition() == typeof(IRequestHandler<,>) ||
             d.ServiceType.GetGenericTypeDefinition() == typeof(INotificationHandler<>)))
            .ToList();
        Assert.Empty(handlerRegistrations);
    }

    [Fact]
    public void AddMediator_ReturnsServiceCollection_ForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FakeQueryHandler).Assembly));

        Assert.Same(services, result);
    }

    [Fact]
    public void AddMediator_HandlerResolution_WorksEndToEnd()
    {
        var services = new ServiceCollection();
        services.AddMediator(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FakeQueryHandler).Assembly));

        using var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();
        var publisher = provider.GetRequiredService<IPublisher>();

        Assert.IsType<MediatorDispatcher>(sender);
        Assert.IsType<MediatorDispatcher>(publisher);
    }
}

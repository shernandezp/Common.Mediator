using System.Reflection;

namespace Common.Mediator.Tests;

public class MediatorConfigurationTests
{
    [Fact]
    public void RegisterServicesFromAssembly_StoresAssembly()
    {
        var config = new MediatorConfiguration();
        var assembly = typeof(MediatorConfigurationTests).Assembly;

        config.RegisterServicesFromAssembly(assembly);

        // Use reflection to access internal Assembly property
        var prop = typeof(MediatorConfiguration).GetProperty("Assembly", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(prop);
        Assert.Same(assembly, prop!.GetValue(config));
    }

    [Fact]
    public void AddBehavior_AddsToBehaviorsList()
    {
        var config = new MediatorConfiguration();

        config.AddBehavior(typeof(IPipelineBehavior<,>), typeof(object));

        var prop = typeof(MediatorConfiguration).GetProperty("Behaviors", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(prop);
        var behaviors = (List<(Type ServiceType, Type ImplementationType)>)prop!.GetValue(config)!;
        Assert.Single(behaviors);
        Assert.Equal(typeof(IPipelineBehavior<,>), behaviors[0].ServiceType);
        Assert.Equal(typeof(object), behaviors[0].ImplementationType);
    }

    [Fact]
    public void AddBehavior_MultipleBehaviors_MaintainsOrder()
    {
        var config = new MediatorConfiguration();

        config.AddBehavior(typeof(IPipelineBehavior<,>), typeof(string));
        config.AddBehavior(typeof(IPipelineBehavior<,>), typeof(int));

        var prop = typeof(MediatorConfiguration).GetProperty("Behaviors", BindingFlags.Instance | BindingFlags.NonPublic);
        var behaviors = (List<(Type ServiceType, Type ImplementationType)>)prop!.GetValue(config)!;
        Assert.Equal(2, behaviors.Count);
        Assert.Equal(typeof(string), behaviors[0].ImplementationType);
        Assert.Equal(typeof(int), behaviors[1].ImplementationType);
    }

    [Fact]
    public void FluentApi_ChainingWorks()
    {
        var config = new MediatorConfiguration();
        var assembly = typeof(MediatorConfigurationTests).Assembly;

        var result = config
            .RegisterServicesFromAssembly(assembly)
            .AddBehavior(typeof(IPipelineBehavior<,>), typeof(object));

        Assert.Same(config, result);
    }

    [Fact]
    public void DefaultState_AssemblyIsNull_BehaviorsIsEmpty()
    {
        var config = new MediatorConfiguration();

        var assemblyProp = typeof(MediatorConfiguration).GetProperty("Assembly", BindingFlags.Instance | BindingFlags.NonPublic);
        var behaviorsProp = typeof(MediatorConfiguration).GetProperty("Behaviors", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.Null(assemblyProp!.GetValue(config));
        var behaviors = (List<(Type, Type)>)behaviorsProp!.GetValue(config)!;
        Assert.Empty(behaviors);
    }
}

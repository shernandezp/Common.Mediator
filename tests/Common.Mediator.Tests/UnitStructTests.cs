namespace Common.Mediator.Tests;

public class UnitStructTests
{
    [Fact]
    public void Value_ReturnsSameInstance()
    {
        var a = Unit.Value;
        var b = Unit.Value;

        Assert.Equal(a, b);
    }

    [Fact]
    public void DefaultUnit_EqualsValue()
    {
        var defaultUnit = default(Unit);
        var value = Unit.Value;

        Assert.Equal(defaultUnit, value);
    }

    [Fact]
    public void Unit_IsValueType()
    {
        Assert.True(typeof(Unit).IsValueType);
    }

    [Fact]
    public void Unit_IsReadonlyStruct()
    {
        var type = typeof(Unit);
        Assert.True(type.IsValueType);
        // readonly structs have IsReadOnly custom attribute
        var attrs = type.CustomAttributes;
        Assert.Contains(attrs, a => a.AttributeType.Name == "IsReadOnlyAttribute");
    }

    [Fact]
    public void Unit_GetHashCode_ConsistentAcrossInstances()
    {
        var a = Unit.Value;
        var b = new Unit();

        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }
}

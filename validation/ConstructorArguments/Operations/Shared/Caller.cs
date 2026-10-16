using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
namespace ConstructorArgumentFixture;
public static class Probe
{
    public static int Run()
    {
        var result = 0;
        var supplied = new string('a', 17);
        if (ReferenceEquals(new ConstructorArgumentAttribute(supplied).ArgumentName, supplied)) result |= 1;
        var property = typeof(Example).GetProperty(nameof(Example.Mode)) ?? throw new InvalidOperationException();
        var metadata = property.GetCustomAttribute<ConstructorArgumentAttribute>() ?? throw new InvalidOperationException();
        var constructor = typeof(Example).GetConstructor([typeof(int)]) ?? throw new InvalidOperationException();
        var recreated = (Example)constructor.Invoke([property.GetValue(new Example(37))]);
        if (metadata.ArgumentName == constructor.GetParameters().Single().Name && recreated.Mode == 37) result |= 2;
        var usage = typeof(ConstructorArgumentAttribute).GetCustomAttribute<AttributeUsageAttribute>() ?? throw new InvalidOperationException();
        if (usage.ValidOn == AttributeTargets.Property && !usage.AllowMultiple && !usage.Inherited) result |= 4;
        var inherited = typeof(Undecorated).GetProperty(nameof(Base.Mode)) ?? throw new InvalidOperationException();
        if (Attribute.GetCustomAttribute(inherited, typeof(ConstructorArgumentAttribute), inherit: true) is null) result |= 8;
        if (DescriptorName(typeof(Example)) == "mode" && DescriptorName(typeof(Inherited)) == "mode" && DescriptorName(typeof(Replaced)) == "replacement") result |= 16;
        return result;
    }
    private static string DescriptorName(Type type)
    {
        var property = TypeDescriptor.GetProperties(type)[nameof(Base.Mode)] ?? throw new InvalidOperationException();
        return property.Attributes[typeof(ConstructorArgumentAttribute)] is ConstructorArgumentAttribute metadata ? metadata.ArgumentName : throw new InvalidOperationException();
    }
    public sealed class Example(int mode)
    {
        [ConstructorArgument("mode")]
        public int Mode { get; } = mode;
    }
    public class Base
    {
        [ConstructorArgument("mode")]
        public virtual int Mode => 1;
    }
    public sealed class Inherited : Base;
    public sealed class Undecorated : Base { public override int Mode => 2; }
    public sealed class Replaced : Base
    {
        [ConstructorArgument("replacement")]
        public override int Mode => 3;
    }
}

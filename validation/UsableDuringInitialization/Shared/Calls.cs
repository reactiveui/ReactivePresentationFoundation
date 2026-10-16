using System;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

public static class UsableInitializationCalls
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Control() => new ConstructorArgumentAttribute("parameter").ArgumentName == "parameter" ? 31 : 0;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Operations()
    {
        var enabled = new UsableDuringInitializationAttribute(usable: true);
        var disabled = new UsableDuringInitializationAttribute(usable: false);
        var type = enabled.GetType();
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>();
        var inherited = Attribute.GetCustomAttribute(typeof(InheritedHost), type, inherit: true);
        var replaced = Attribute.GetCustomAttribute(typeof(ReplacedHost), type, inherit: true);
        var property = type.GetProperty("Usable") ?? throw new InvalidOperationException("Missing capability getter.");
        return enabled.Usable && !disabled.Usable && type.IsSealed && type.Assembly.GetName().Name == "System.Xaml"
            && usage is { ValidOn: AttributeTargets.Class, AllowMultiple: false, Inherited: true }
            && inherited is not null && (bool)property.GetValue(inherited)!
            && replaced is not null && !(bool)property.GetValue(replaced)!
            && TypeDescriptor.GetAttributes(new InheritedHost())[type] is Attribute descriptor && (bool)property.GetValue(descriptor)!
            && TypeDescriptor.GetAttributes(new ReplacedHost())[type] is Attribute replacement && !(bool)property.GetValue(replacement)!
            ? 31 : 0;
    }

    [UsableDuringInitialization(true)]
    private class BaseHost;

    private sealed class InheritedHost : BaseHost;

    [UsableDuringInitialization(false)]
    private sealed class ReplacedHost : BaseHost;
}

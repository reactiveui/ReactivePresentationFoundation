using System.Windows;
using System.Windows.Markup;
namespace IQueryAmbientFixture;
public static class Probe
{
    public static int Run()
    {
        var element = new DerivedElement();
        IQueryAmbient ambient = element;
        if (ambient.IsAmbientPropertyAvailable("Resources")) throw new InvalidOperationException("Empty local scope was reported available.");
        element.Resources.Add("resource", new object());
        if (!ambient.IsAmbientPropertyAvailable("Resources")) throw new InvalidOperationException("Local scope was not available.");
        element.Resources.Clear();
        element.Resources.MergedDictionaries.Add(new ResourceDictionary());
        if (!ambient.IsAmbientPropertyAvailable("Resources")) throw new InvalidOperationException("Merged scope was not available.");
        element.Resources.MergedDictionaries.Clear();
        if (ambient.IsAmbientPropertyAvailable("Resources")) throw new InvalidOperationException("Removed scope was still available.");
        IQueryAmbient ordinary = new OrdinaryAmbient();
        IQueryAmbient explicitScope = new ExplicitAmbient();
        var nullable = new NullableAmbient();
        if (!ordinary.IsAmbientPropertyAvailable("custom") || !explicitScope.IsAmbientPropertyAvailable("custom") || nullable.IsAmbientPropertyAvailable(null)) throw new InvalidOperationException("User interface implementations changed.");
        return 31;
    }
}
public sealed class DerivedElement : FrameworkElement { }
public sealed class OrdinaryAmbient : IQueryAmbient
{
    public bool IsAmbientPropertyAvailable(string propertyName) => propertyName == "custom";
}
public sealed class ExplicitAmbient : IQueryAmbient
{
    bool IQueryAmbient.IsAmbientPropertyAvailable(string propertyName) => propertyName == "custom";
}
public sealed class NullableAmbient : IQueryAmbient
{
    public bool IsAmbientPropertyAvailable(string? propertyName) => propertyName == "custom";
}

using System.Windows;
using System.Windows.Markup;
public sealed class NullableAmbient : IQueryAmbient
{
    public bool IsAmbientPropertyAvailable(string? propertyName) => propertyName == "Resources";
}
public sealed class OrdinaryAmbient : IQueryAmbient
{
    public bool IsAmbientPropertyAvailable(string propertyName) => propertyName == "Resources";
}
public sealed class ExplicitAmbient : IQueryAmbient
{
    bool IQueryAmbient.IsAmbientPropertyAvailable(string propertyName) => propertyName == "Resources";
}
public static class FrameworkAmbientConsumer
{
    public static bool Read(FrameworkElement element) => ((IQueryAmbient)element).IsAmbientPropertyAvailable("Resources");
}

using System.Windows.Markup;
public static class AmbientCalls
{
    public static bool Forward(IQueryAmbient scope, string? propertyName) => scope.IsAmbientPropertyAvailable(propertyName);
}

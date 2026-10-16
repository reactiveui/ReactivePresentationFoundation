using System.Windows.Markup;
public static class ConstructorArgumentCalls
{
    public static string Forward(string? argumentName)
        => new ConstructorArgumentAttribute(argumentName: argumentName).ArgumentName;
}

using System.Windows.Markup;

public static class LegacyWarnings
{
    public static Type GetExpressionType() => new MarkupExtensionReturnTypeAttribute(typeof(int), typeof(string)).ExpressionType;
}

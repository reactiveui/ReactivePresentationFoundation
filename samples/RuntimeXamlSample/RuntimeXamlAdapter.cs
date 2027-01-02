namespace RuntimeXamlSample;

internal static class RuntimeXamlAdapter
{
    internal static object Parse(string xaml) => System.Windows.Markup.XamlReader.Parse(xaml);

    internal static string Save(object value) => System.Windows.Markup.XamlWriter.Save(value);
}

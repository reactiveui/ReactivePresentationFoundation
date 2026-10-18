namespace RuntimeXamlSample;

internal static class RuntimeXamlAdapter
{
    internal static object Parse(string xaml)
    {
#if RPF_PORTABLE
        return System.Xaml.XamlServices.Parse(xaml);
#else
        return System.Windows.Markup.XamlReader.Parse(xaml);
#endif
    }

    internal static string Save(object value)
    {
#if RPF_PORTABLE
        return System.Xaml.XamlServices.Save(value);
#else
        return System.Windows.Markup.XamlWriter.Save(value);
#endif
    }
}

using System.Windows;
using System.Windows.Markup;

public static class ResourceInitializationSupplementalCalls
{
    public static int UnsupportedNames()
    {
        var dictionary = new ResourceDictionary();
        INameScope names = dictionary;
        foreach (var name in new string?[] { null, "", "invalid name", "valid" })
        {
            if (dictionary.FindName(name) is not null || names.FindName(name) is not null)
            {
                return 0;
            }

            if (!Unsupported(() => dictionary.RegisterName(name, null)) ||
                !Unsupported(() => names.RegisterName(name, new object())) ||
                !Unsupported(() => dictionary.UnregisterName(name)) ||
                !Unsupported(() => names.UnregisterName(name)))
            {
                return 0;
            }
        }

        return dictionary.Count == 0 ? 31 : 0;
    }

    private static bool Unsupported(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (NotSupportedException)
        {
            return true;
        }
    }
}

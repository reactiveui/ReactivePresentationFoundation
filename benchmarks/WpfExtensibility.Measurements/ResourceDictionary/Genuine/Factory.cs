using System.Runtime.CompilerServices;
using System.Windows;

public static class DictionaryFactories
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object Ordinary() => new ResourceDictionary();

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object Derived() => new ObservedDerivedDictionary();
}

public class ObservedDerivedDictionary : ResourceDictionary
{
}

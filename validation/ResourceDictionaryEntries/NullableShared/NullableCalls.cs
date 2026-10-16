#nullable enable
using System.Collections;
using System.Windows;

/// <summary>Ordinary WPF nullable forwarding and null literals; compile-only invalid inputs remain unexecuted.</summary>
public static class ResourceDictionaryNullableCalls
{
    public static bool ForwardContains(ResourceDictionary dictionary, object? key) => dictionary.Contains(key);
    public static bool NullContains(ResourceDictionary dictionary) => dictionary.Contains(null);
    public static void ForwardRemove(ResourceDictionary dictionary, object? key) => dictionary.Remove(key);
    public static void NullRemove(ResourceDictionary dictionary) => dictionary.Remove(null);
    public static void ForwardCopy(ResourceDictionary dictionary, DictionaryEntry[]? array) => dictionary.CopyTo(array, 0);
    public static void NullCopy(ResourceDictionary dictionary) => dictionary.CopyTo(null, 0);
    public static void ForwardAdd(ResourceDictionary dictionary, object? key, object? value) => dictionary.Add(key, value);
    public static void ForwardSetter(ResourceDictionary dictionary, object? key, object? value) => dictionary[key] = value;
    public static object ForwardGetter(ResourceDictionary dictionary, object? key) => dictionary[key];
    public static ICollection Keys(ResourceDictionary dictionary) => dictionary.Keys;
    public static ICollection Values(ResourceDictionary dictionary) => dictionary.Values;
    public static IDictionaryEnumerator Enumerator(ResourceDictionary dictionary) => dictionary.GetEnumerator();
}

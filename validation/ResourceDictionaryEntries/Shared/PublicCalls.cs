using System.Collections;
using System.Diagnostics;
using System.Windows;

/// <summary>Ordinary WPF calls shared unchanged by the genuine reference and actual source SDK builds.</summary>
public static class ResourceDictionaryEntryCalls
{
    private static object? _sink;

    public static int BaseLookup()
    {
        var dictionary = new ResourceDictionary { ["entry"] = "stored" };
        return Equals(dictionary["entry"], "stored") && dictionary.Count == 1 ? 31 : 1;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "Exercises the canonical nongeneric interface ABI and its dispatch.")]
    public static int CanonicalDictionary()
    {
        var dictionary = new ResourceDictionary { ["entry"] = "stored", ["null"] = null! };
        IDictionary map = dictionary;
        ICollection keys = dictionary.Keys;
        ICollection values = dictionary.Values;
        if (!dictionary.Contains("entry") || !map.Contains("null") || !dictionary.Contains("null") || dictionary.IsFixedSize || map.IsReadOnly || keys.Count != 2 || values.Count != 2) return 1;
        var entries = new DictionaryEntry[2];
        dictionary.CopyTo(entries, 0);
        if (entries.Length != dictionary.Count || !Array.Exists(entries, entry => Equals(entry.Key, "null") && entry.Value is null)) return 1;
        var copied = new object[2];
        ((ICollection)dictionary).CopyTo(copied, 0);
        if (copied[0] is not DictionaryEntry || copied[1] is not DictionaryEntry || ((ICollection)dictionary).SyncRoot is null) return 1;
        map.Add("third", "added");
        map.Remove("entry");
        return map.Count == 2 && !map.Contains("entry") && Equals(map["third"], "added") ? 31 : 1;
    }

    public static int CanonicalRemove()
    {
        var dictionary = new ResourceDictionary { ["entry"] = "stored" };
        dictionary.Remove("entry");
        dictionary.Remove("missing");
        return dictionary.Count == 0 ? 31 : 1;
    }

    public static int CanonicalEnumeration()
    {
        var dictionary = new ResourceDictionary { ["entry"] = "stored", ["null"] = null! };
        IDictionaryEnumerator enumerator = dictionary.GetEnumerator();
        var count = 0;
        while (enumerator.MoveNext())
        {
            if (!Equals(enumerator.Entry.Key, enumerator.Key) || !Equals(enumerator.Entry.Value, enumerator.Value) || enumerator.Current is not DictionaryEntry) return 1;
            count++;
        }
        enumerator.Reset();
        var reset = enumerator.MoveNext();
        var foreachCount = 0;
        foreach (DictionaryEntry entry in dictionary)
        {
            if (!dictionary.Contains(entry.Key)) return 1;
            foreachCount++;
        }
        return count == 2 && foreachCount == 2 && reset ? 31 : 1;
    }

    public static int RawHooksAndRemovalRefresh()
    {
        var dictionary = new HookDictionary { ["entry"] = "stored" };
        if (!Equals(dictionary["entry"], "requested") || dictionary.Calls != 1) return 1;
        var entries = new DictionaryEntry[1];
        dictionary.CopyTo(entries, 0);
        var enumerator = dictionary.GetEnumerator();
        if (!enumerator.MoveNext() || !Equals(enumerator.Value, "stored") || !Equals(entries[0].Value, "stored") || !dictionary.Contains("entry") || dictionary.Calls != 1) return 1;
        var element = new FrameworkElement();
        element.Resources["width"] = 11d;
        element.SetResourceReference(FrameworkElement.WidthProperty, "width");
        if (element.Width != 11d) return 1;
        element.Resources.Remove("width");
        return double.IsNaN(element.Width) ? 31 : 1;
    }

    public static object Measure(string name)
    {
        var dictionary = new ResourceDictionary { ["entry"] = new object() };
        var destination = new DictionaryEntry[1];
        Action action = name switch
        {
            "construction" => () => _sink = new ResourceDictionary(),
            "lookup" => () => _sink = dictionary["entry"],
            "keys" => () => _sink = dictionary.Keys,
            "values" => () => _sink = dictionary.Values,
            "enumeration" => () => _sink = dictionary.GetEnumerator(),
            "copy" => () => { dictionary.CopyTo(destination, 0); _sink = destination[0].Value; },
            "contains" => () => _sink = dictionary.Contains("entry") ? dictionary : null,
            "remove" => () => { dictionary["temporary"] = dictionary; dictionary.Remove("temporary"); _sink = dictionary; },
            "allocation-control" => () => _sink = new byte[4096],
            _ => throw new ArgumentException("Unknown measurement.", nameof(name)),
        };
        for (var index = 0; index < 128; index++) action();
        const int Iterations = 4096;
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) action();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations = Iterations, bytes, bytesPerOperation = bytes / (double)Iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null };
    }

    private sealed class HookDictionary : ResourceDictionary
    {
        internal int Calls { get; private set; }

#nullable disable
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            Calls++;
            value = "requested";
            canCache = false;
        }
#nullable enable
    }
}

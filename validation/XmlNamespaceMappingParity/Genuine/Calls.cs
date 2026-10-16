using System.ComponentModel;
using System.Windows.Data;

public static class Calls
{
    public static string[] Run()
    {
        var rows = new List<string>();
        void Observe(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + (action()?.ToString() ?? "<null>")); }
            catch (Exception ex) { rows.Add(name + "=!" + ex.GetType().FullName + ":" + (ex is ArgumentException a ? a.ParamName : "") + ":" + ex.Message); }
        }
        string State(XmlNamespaceMapping value) => (value.Prefix is null ? "<null>" : "[" + value.Prefix + "]") + "/" + (value.Uri is null ? "<null>" : "[" + value.Uri.OriginalString + "]");
        foreach (string? prefix in new string?[] { null, "", "p", "xml", "xmlns", "a:b", "a b", "\0", "é", "😀" })
        foreach (Uri? uri in new Uri?[] { null, new("", UriKind.Relative), new("path", UriKind.Relative), new("urn:test"), new("https://example.test/a") })
        {
            string key = "ctor:" + (prefix is null ? "null" : prefix.Replace("\0", "NUL")) + ":" + (uri?.OriginalString ?? "null");
            Observe(key, () => State(new XmlNamespaceMapping(prefix!, uri!)));
            var initialized = new XmlNamespaceMapping();
            ((ISupportInitialize)initialized).BeginInit();
            initialized.Prefix = prefix!;
            initialized.Uri = uri!;
            Observe(key + ":initialized", () => { ((ISupportInitialize)initialized).EndInit(); return State(initialized); });
            rows.Add(key + ":afterInitialized=" + State(initialized));
        }
        foreach (string sequence in new[] { "E", "BE", "BBEE", "BPE", "BUE", "PUE", "UEPE", "EBPUE", "BEPUE", "BPUENP", "BPUENU", "BPUENBPUETE", "BNUE", "BPVE", "BPPUUEE" })
        {
            var value = new XmlNamespaceMapping();
            rows.Add(sequence + ":initial=" + State(value));
            int step = 0;
            foreach (char operation in sequence)
            {
                Observe(sequence + ":" + step++ + operation, () => { switch (operation) { case 'B': ((ISupportInitialize)value).BeginInit(); break; case 'E': ((ISupportInitialize)value).EndInit(); break; case 'P': value.Prefix = "p"; break; case 'U': value.Uri = new Uri("urn:test"); break; case 'N': value.Prefix = null!; break; case 'V': value.Uri = null!; break; case 'T': value.Prefix = ""; break; } return State(value); });
                rows.Add(sequence + ":state=" + State(value));
            }
        }
        var target = new XmlNamespaceMapping("p", new Uri("urn:test"));
        foreach (string? prefix in new string?[] { "p", "q", "", null })
        { Observe("setPrefix:" + (prefix ?? "null"), () => { target.Prefix = prefix!; return State(target); }); rows.Add("afterPrefix=" + State(target)); }
        foreach (Uri? uri in new Uri?[] { new("urn:test"), new("urn:other"), new("relative", UriKind.Relative), new("", UriKind.Relative), null })
        { Observe("setUri:" + (uri?.OriginalString ?? "null"), () => { target.Uri = uri!; return State(target); }); rows.Add("afterUri=" + State(target)); }
        var values = new XmlNamespaceMapping?[] { null, new(), new(), new("", new Uri("urn:test")), new("p", new Uri("urn:test")), new("p", new Uri("URN:test")), new("p", new Uri("urn:other")), new("q", new Uri("urn:test")), new("p", new Uri("relative", UriKind.Relative)), new("p", new Uri("relative", UriKind.Relative)), new Derived("p", new Uri("urn:test")), new Hostile("p", new Uri("urn:test")), new(null!, new Uri("urn:test")), new("p", null!), new("p", new HostileUri()), new("p", new HostileUri()) };
        for (int a = 0; a < values.Length; a++)
        for (int b = 0; b < values.Length; b++)
        {
            int x = a, y = b;
            Observe($"eq:{a},{b}", () => $"{values[x] == values[y]}/{values[x] != values[y]}/{values[x]?.Equals(values[y])}/{values[x]?.Equals((object?)values[y])}/{object.Equals(values[x], values[y])}");
            Observe($"op:{a},{b}", () => $"{values[x] == values[y]}/{values[x] != values[y]}");
        }
        for (int index = 1; index < values.Length; index++)
        {
            var value = values[index]!;
            Observe("hash:" + index, () => $"stable={value.GetHashCode() == value.GetHashCode()};prefixPlusUri={value.GetHashCode() == unchecked((value.Prefix?.GetHashCode() ?? 0) + (value.Uri?.GetHashCode() ?? 0))};equalsPeer={value.GetHashCode() == values[4]!.GetHashCode()}");
            Observe("equalsOther:" + index, () => value.Equals("p"));
        }
        var consumer = new XmlNamespaceMapping();
        ((ISupportInitialize)consumer).BeginInit();
        var properties = TypeDescriptor.GetProperties(consumer);
        Observe("descriptor:prefix", () => { properties["Prefix"]!.SetValue(consumer, "consumer"); return State(consumer); });
        Observe("descriptor:uri", () => { properties["Uri"]!.SetValue(consumer, new Uri("urn:consumer")); return State(consumer); });
        Observe("descriptor:initialized", () => { ((ISupportInitialize)consumer).BeginInit(); ((ISupportInitialize)consumer).EndInit(); return State(consumer); });
        Observe("descriptor:read", () => $"{properties["Prefix"]!.GetValue(consumer)}/{properties["Uri"]!.GetValue(consumer)}/{properties["Prefix"]!.IsReadOnly}/{properties["Uri"]!.IsReadOnly}");
        return rows.ToArray();
    }
    private sealed class HostileUri() : Uri("urn:hostile")
    {
        public override bool Equals(object? comparand) => throw new InvalidOperationException("hostile-uri-equals");
        public override int GetHashCode() => throw new InvalidOperationException("hostile-uri-hash");
    }
    private sealed class Derived(string prefix, Uri uri) : XmlNamespaceMapping(prefix, uri);
    private sealed class Hostile(string prefix, Uri uri) : XmlNamespaceMapping(prefix, uri)
    {
        public override bool Equals(object? obj) => throw new InvalidOperationException("hostile-equals");
        public override int GetHashCode() => throw new InvalidOperationException("hostile-hash");
    }
}

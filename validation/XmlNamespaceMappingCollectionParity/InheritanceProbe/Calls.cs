using System.Collections;
using System.Windows.Data;
using System.Xml;

public static class InheritanceCalls
{
    public static string[] Run()
    {
        var rows = new List<string>();
        void Observe(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + (action()?.ToString() ?? "<null>")); }
            catch (Exception ex) { rows.Add(name + "=!" + ex.GetType().FullName + ":" + (ex is ArgumentException a ? a.ParamName : "") + ":" + ex.Message); }
        }
        foreach (string variant in new[] { "custom", "seed", "empty", "null", "wrong", "throw", "nullItem", "prefixNull", "uriNull" })
        {
            var value = new Enumerated(variant); value.AddNamespace("seed", "urn:seed");
            Observe(variant + ":count", () => value.Count);
            Observe(variant + ":generic", () => { using var e = ((IEnumerable<XmlNamespaceMapping>)value).GetEnumerator(); var parts = new List<string>(); while (e.MoveNext()) parts.Add(e.Current.Prefix); return string.Join(";", parts); });
            Observe(variant + ":protected", () => { using var e = value.Direct(); var parts = new List<string>(); while (e.MoveNext()) parts.Add(e.Current.Prefix); return string.Join(";", parts); });
            Observe(variant + ":copy", () => { var array = new XmlNamespaceMapping[3]; value.CopyTo(array, 0); return string.Join(";", array.Select(item => item?.Prefix ?? "<null>")); });
            Observe(variant + ":clear", () => { value.Clear(); return "seed=" + value.LookupNamespace("seed") + ";remove=" + value.Last; });
        }
        var normal = new RemovalOverride(); normal.AddNamespace("seed", "urn:seed");
        Observe("removeOverride:clear", () => { normal.Clear(); return "seed=" + normal.LookupNamespace("seed") + ";remove=" + normal.Last; });
        var scoped = new ScopeOverride(); scoped.AddNamespace("outer", "urn:outer"); scoped.PushScope(); scoped.AddNamespace("inner", "urn:inner");
        Observe("scopeOverride:count", () => scoped.Count + ":" + scoped.Last);
        Observe("scopeOverride:clear", () => { scoped.Clear(); return "outer=" + scoped.LookupNamespace("outer") + ";inner=" + scoped.LookupNamespace("inner") + ";scope=" + scoped.Last; });
        var iterator = new DisposalOverride();
        Observe("disposal:count", () => iterator.Count + ":" + iterator.Disposed);
        Observe("disposal:copy", () => { iterator.Disposed = false; iterator.CopyTo(new XmlNamespaceMapping[1], 0); return iterator.Disposed; });
        Observe("disposal:clear", () => { iterator.Disposed = false; iterator.Clear(); return iterator.Disposed; });
        return rows.ToArray();
    }
    private sealed class Enumerated(string variant) : XmlNamespaceMappingCollection
    {
        public string? Last;
        public IEnumerator<XmlNamespaceMapping> Direct() => ProtectedGetEnumerator();
        public override IEnumerator GetEnumerator() => variant switch
        {
            "custom" => new[] { new XmlNamespaceMapping("custom", new Uri("urn:custom")) }.GetEnumerator(),
            "seed" => new[] { new XmlNamespaceMapping("seed", new Uri("urn:seed")) }.GetEnumerator(),
            "empty" => Array.Empty<object>().GetEnumerator(),
            "null" => null!,
            "wrong" => new object[] { "wrong" }.GetEnumerator(),
            "nullItem" => new object?[] { null }.GetEnumerator(),
            "prefixNull" => new[] { new XmlNamespaceMapping(null!, new Uri("urn:seed")) }.GetEnumerator(),
            "uriNull" => new[] { new XmlNamespaceMapping("seed", null!) }.GetEnumerator(),
            _ => throw new InvalidOperationException("custom-enumerator-failure"),
        };
        public override void RemoveNamespace(string prefix, string uri) => Last = prefix + ":" + uri;
    }
    private sealed class RemovalOverride : XmlNamespaceMappingCollection
    {
        public string? Last;
        public override void RemoveNamespace(string prefix, string uri) => Last = prefix + ":" + uri;
    }
    private sealed class ScopeOverride : XmlNamespaceMappingCollection
    {
        public string? Last;
        public override IDictionary<string, string> GetNamespacesInScope(XmlNamespaceScope scope) { Last = scope.ToString(); return base.GetNamespacesInScope(scope); }
    }
    private sealed class DisposalOverride : XmlNamespaceMappingCollection
    {
        public bool Disposed;
        public override IEnumerator GetEnumerator() => new Cursor(this);
        private sealed class Cursor(DisposalOverride owner) : IEnumerator, IDisposable
        {
            private int _position;
            public object Current => new XmlNamespaceMapping("p", new Uri("urn:p"));
            public bool MoveNext() => _position++ == 0;
            public void Reset() => _position = 0;
            public void Dispose() => owner.Disposed = true;
        }
    }
}

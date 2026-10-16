using System.Collections;
using System.Windows.Data;
using System.Windows.Markup;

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
        string Mapping(XmlNamespaceMapping? item) => item is null ? "<null>" : "[" + (item.Prefix ?? "<null>") + "]/[" + (item.Uri?.OriginalString ?? "<null>") + "]";
        string State(XmlNamespaceMappingCollection value) => value.Count + ":" + string.Join(";", ((IEnumerable<XmlNamespaceMapping>)value).Select(Mapping));
        void Snap(string name, XmlNamespaceMappingCollection value)
        {
            Observe(name + ":state", () => State(value));
            Observe(name + ":nonGeneric", () => { var e = value.GetEnumerator(); var parts = new List<string>(); while (e.MoveNext()) parts.Add(e.Current?.ToString() ?? "<null>"); return string.Join(";", parts); });
        }
        var empty = new Exposed();
        Observe("initial:readonly", () => empty.IsReadOnly);
        Snap("initial", empty);
        Observe("initial:containsNull", () => empty.Contains(null!));
        Observe("initial:removeNull", () => empty.Remove(null!));
        foreach (string? prefix in new string?[] { null, "", "p", "xml", "xmlns", "a:b", "a b", "\0" })
        foreach (Uri? uri in new Uri?[] { null, new("", UriKind.Relative), new("relative/path", UriKind.Relative), new("urn:test"), new("http://www.w3.org/XML/1998/namespace"), new("http://www.w3.org/2000/xmlns/") })
        {
            string key = "add:" + (prefix?.Replace("\0", "NUL") ?? "null") + ":" + (uri?.OriginalString ?? "null");
            var value = new Exposed();
            var item = new XmlNamespaceMapping(prefix!, uri!);
            Observe(key, () => { value.Add(item); return State(value); });
            Observe(key + ":contains", () => value.Contains(item));
            Observe(key + ":remove", () => value.Remove(item));
            Snap(key, value);
        }
        Observe("add:null", () => { empty.Add(null!); return State(empty); });
        foreach (object? item in new object?[] { null, "text", 1, new XmlNamespaceMapping("p", new Uri("urn:p")) })
        {
            var value = new Exposed();
            Observe("child:" + (item?.GetType().FullName ?? "null"), () => { ((IAddChild)value).AddChild(item!); return State(value); });
            Observe("protectedChild:" + (item?.GetType().FullName ?? "null"), () => { value.Child(item!); return State(value); });
        }
        foreach (string? text in new string?[] { null, "", " ", "\t\r\n", "x", " x ", "\u00a0" })
        {
            var value = new Exposed();
            Observe("text:" + (text ?? "null"), () => { ((IAddChild)value).AddText(text!); return State(value); });
            Observe("protectedText:" + (text ?? "null"), () => { value.Text(text!); return State(value); });
        }
        var duplicates = new Exposed();
        foreach (var item in new[] { new XmlNamespaceMapping("p", new("urn:one")), new XmlNamespaceMapping("q", new("urn:two")), new XmlNamespaceMapping("p", new("urn:one")), new XmlNamespaceMapping("p", new("urn:three")), new XmlNamespaceMapping("", new("urn:default")) })
        { Observe("duplicates:add:" + Mapping(item), () => { duplicates.Add(item); return State(duplicates); }); }
        foreach (var item in new[] { new XmlNamespaceMapping("p", new("urn:one")), new XmlNamespaceMapping("p", new("urn:three")), new XmlNamespaceMapping("q", new("urn:other")), new XmlNamespaceMapping("missing", new("urn:one")), new XmlNamespaceMapping(null!, null!) })
        { Observe("duplicates:contains:" + Mapping(item), () => duplicates.Contains(item)); Observe("duplicates:remove:" + Mapping(item), () => duplicates.Remove(item)); Snap("duplicates:after", duplicates); }
        var scopes = new Exposed();
        Observe("scope:addOuter", () => { scopes.AddNamespace("a", "urn:outer"); scopes.AddNamespace("b", "urn:b"); return State(scopes); });
        scopes.PushScope();
        Observe("scope:addInner", () => { scopes.AddNamespace("a", "urn:inner"); scopes.AddNamespace("c", "urn:c"); return State(scopes); });
        Observe("scope:containsOuter", () => scopes.Contains(new("a", new("urn:outer"))));
        Observe("scope:removeOuter", () => scopes.Remove(new("a", new("urn:outer"))));
        Observe("scope:removeInner", () => scopes.Remove(new("a", new("urn:inner"))));
        Snap("scope:removedInner", scopes);
        Observe("scope:clear", () => { scopes.Clear(); return State(scopes); });
        Observe("scope:pop", () => { scopes.PopScope(); return State(scopes); });
        scopes.Clear(); Snap("scope:clearedOuter", scopes);
        var copying = new Exposed(); copying.AddNamespace("p", "urn:p"); copying.AddNamespace("q", "relative");
        foreach (int size in new[] { 0, 1, 2, 3, 5 })
        foreach (int index in new[] { -1, 0, 1, 2, 5 })
        { Observe($"copy:{size}:{index}", () => { var array = new XmlNamespaceMapping[size]; copying.CopyTo(array, index); return string.Join(";", array.Select(Mapping)); }); }
        Observe("copy:null", () => { copying.CopyTo(null!, 0); return "ok"; });
        var cursor = new Exposed(); cursor.AddNamespace("p", "urn:p");
        var generic = ((IEnumerable<XmlNamespaceMapping>)cursor).GetEnumerator();
        Observe("generic:before", () => Mapping(generic.Current));
        Observe("generic:move", () => generic.MoveNext());
        Observe("generic:current", () => Mapping(generic.Current));
        cursor.AddNamespace("q", "urn:q");
        Observe("generic:mutationMove", () => generic.MoveNext());
        Observe("generic:mutationCurrent", () => Mapping(generic.Current));
        Observe("generic:end", () => generic.MoveNext());
        Observe("generic:endCurrent", () => Mapping(generic.Current));
        Observe("generic:reset", () => { generic.Reset(); return "ok"; }); generic.Dispose();
        Observe("protected:enumeration", () => { var e = cursor.Protected(); var parts = new List<string>(); while (e.MoveNext()) parts.Add(Mapping((XmlNamespaceMapping)e.Current)); return string.Join(";", parts); });
        var relative = new Exposed();
        foreach (string uri in new[] { "", "relative", "urn:test", "https://EXAMPLE.test:443/a%20b", "http://[", "x y", "#fragment" })
        { Observe("conversion:" + uri, () => { relative.AddNamespace("p", uri); return State(relative); }); }
        var intercept = new Overrides();
        Observe("virtual:child", () => { ((IAddChild)intercept).AddChild(new object()); return intercept.Last; });
        Observe("virtual:text", () => { ((IAddChild)intercept).AddText("abc"); return intercept.Last; });
        Observe("virtual:generic", () => { using var e = ((IEnumerable<XmlNamespaceMapping>)intercept).GetEnumerator(); return e.MoveNext() + ":" + Mapping(e.Current); });
        Observe("virtual:count", () => intercept.Count);
        Observe("virtual:nonGeneric", () => { var e = intercept.GetEnumerator(); var parts = new List<string>(); while (e.MoveNext()) parts.Add(e.Current?.ToString() ?? "<null>"); return string.Join(";", parts); });
        var spelling = new Exposed();
        foreach (var uri in new[] { new Uri("https://EXAMPLE.test:443/a%20b"), new Uri("HTTP://example.test/a"), new Uri("a%20b", UriKind.Relative) })
        {
            var mapping = new XmlNamespaceMapping("u", uri);
            Observe("uriSpelling:add:" + uri.OriginalString, () => { spelling.Add(mapping); return spelling.LookupNamespace("u"); });
            Observe("uriSpelling:contains:" + uri.OriginalString, () => spelling.Contains(mapping));
            Observe("uriSpelling:state:" + uri.OriginalString, () => State(spelling));
        }
        var hooks = new ManagerOverrides();
        Observe("manager:add", () => { hooks.Add(new("p", new Uri("https://EXAMPLE.test:443/a%20b"))); return hooks.Last; });
        Observe("manager:contains", () => hooks.Contains(new("p", new Uri("urn:lookup"))));
        Observe("manager:remove", () => hooks.Remove(new("p", new Uri("urn:lookup"))) + ":" + hooks.Last);
        var blank = new Exposed();
        foreach (int index in new[] { -1, 0, 1, 2 }) Observe("emptyCopy:" + index, () => { blank.CopyTo(new XmlNamespaceMapping[1], index); return "ok"; });
        var deferred = new Exposed(); var deferredCursor = ((IEnumerable<XmlNamespaceMapping>)deferred).GetEnumerator();
        deferred.AddNamespace("later", "urn:later");
        Observe("deferred:move", () => deferredCursor.MoveNext()); Observe("deferred:current", () => Mapping(deferredCursor.Current)); deferredCursor.Dispose();
        var cleared = new Exposed(); cleared.AddNamespace("p", "urn:p"); cleared.AddNamespace("q", "urn:q");
        var clearedCursor = ((IEnumerable<XmlNamespaceMapping>)cleared).GetEnumerator(); clearedCursor.MoveNext(); cleared.RemoveNamespace("q", "urn:q");
        Observe("cursorRemoved:next", () => clearedCursor.MoveNext()); Observe("cursorRemoved:current", () => Mapping(clearedCursor.Current)); clearedCursor.Dispose();
        return rows.ToArray();
    }
    private sealed class ManagerOverrides : XmlNamespaceMappingCollection
    {
        public string? Last;
        public override void AddNamespace(string prefix, string uri) => Last = "add:" + prefix + ":" + uri;
        public override string? LookupNamespace(string prefix) => "urn:lookup";
        public override void RemoveNamespace(string prefix, string uri) => Last = "remove:" + prefix + ":" + uri;
    }
    private class Exposed : XmlNamespaceMappingCollection
    {
        public void Child(object value) => AddChild(value);
        public void Text(string text) => AddText(text);
        public IEnumerator Protected() => ProtectedGetEnumerator();
    }
    private sealed class Overrides : XmlNamespaceMappingCollection
    {
        public string? Last;
        protected override void AddChild(object value) => Last = "child:" + value.GetType().Name;
        protected override void AddText(string text) => Last = "text:" + text;
    }
}

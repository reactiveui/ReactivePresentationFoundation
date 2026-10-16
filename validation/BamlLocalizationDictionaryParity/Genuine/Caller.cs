using System.Collections;
using System.Text.Json;
using System.Windows.Markup.Localizer;

public static class Caller
{
    public static string Observe()
    {
        var rows = new List<object>();
        Record("default", () => { var d = new BamlLocalizationDictionary(); return State(d); });
        Record("root", () => new { new BamlLocalizationDictionary().RootElementKey });
        foreach (var mode in new[] { "typed", "interface" })
        {
            Record(mode + "-missing-index", () => mode == "typed" ? dMissing() : ((IDictionary)new BamlLocalizationDictionary())[Key("missing")]);
            Record(mode + "-operations", () => {
                var d = new BamlLocalizationDictionary(); var k = Key("a"); var v = Value("one"); var i = (IDictionary)d;
                if (mode == "typed") d.Add(k, v); else i.Add(k, v);
                var before = State(d); var same = ReferenceEquals(v, d[k]); var equivalent = d[Key("a")].Content;
                if (mode == "typed") d[k] = Value("two"); else i[k] = Value("two");
                var replaced = d[k].Content; var contains = d.Contains(k); var missing = d.Contains(Key("missing"));
                if (mode == "typed") { d.Remove(Key("missing")); d.Remove(k); } else { i.Remove(Key("missing")); i.Remove(k); }
                return new { before, same, equivalent, replaced, contains, missing, after = State(d) };
            });
            foreach (var op in new[] { "add", "set", "get", "contains", "remove" })
            foreach (var badKey in new[] { "null", "wrong", "valid" })
            foreach (var badValue in new[] { "null", "wrong", "valid" })
            {
                if (mode == "typed" && (badKey == "wrong" || badValue == "wrong")) continue;
                Record($"{mode}:{op}:{badKey}:{badValue}", () => {
                    var d = new BamlLocalizationDictionary(); object? k = badKey == "null" ? null : badKey == "wrong" ? "wrong" : Key("a"); object? v = badValue == "null" ? null : badValue == "wrong" ? "wrong" : Value("one");
                    object? result = null;
                    if (mode == "interface") { var i = (IDictionary)d; switch(op) { case "add": i.Add(k!, v); break; case "set": i[k!] = v; break; case "get": result = i[k!]; break; case "contains": result = i.Contains(k!); break; case "remove": i.Remove(k!); break; } }
                    else { switch(op) { case "add": d.Add((BamlLocalizableResourceKey)k!, (BamlLocalizableResource)v!); break; case "set": d[(BamlLocalizableResourceKey)k!] = (BamlLocalizableResource)v!; break; case "get": result = d[(BamlLocalizableResourceKey)k!]; break; case "contains": result = d.Contains((BamlLocalizableResourceKey)k!); break; case "remove": d.Remove((BamlLocalizableResourceKey)k!); break; } }
                    return new { result = result is BamlLocalizableResource r ? r.Content : result, state = State(d) };
                });
            }
        }
        Record("duplicate", () => { var d = Filled(); d.Add(Key("a"), Value("duplicate")); return State(d); });
        Record("clear", () => { var d = Filled(); var keys = d.Keys; var values = d.Values; d.Clear(); return new { state = State(d), keys = keys.Count, values = values.Count }; });
        Record("views", () => { var d = Filled(); var keys = d.Keys; var values = d.Values; var before = new { keys = View(keys), values = View(values) }; d.Add(Key("b"), Value("two")); return new { before, keys = View(keys), values = View(values), keysIdentity = ReferenceEquals(keys, d.Keys), valuesIdentity = ReferenceEquals(values, d.Values), syncRootSame = ReferenceEquals(((ICollection)d).SyncRoot, keys.SyncRoot) }; });
        foreach (var kind in new[] { "typed", "collection", "keys", "values" })
        foreach (var arrayKind in new[] { "null", "entry", "object", "key", "value", "string", "rank2", "lower" })
        foreach (var index in new[] { -1, 0, 1, 2, 3 })
        {
            Record($"copyto:{kind}:{arrayKind}:{index}", () => {
                var d = Filled(); Array? a = arrayKind switch { "null" => null, "entry" => new DictionaryEntry[2], "object" => new object[2], "key" => new BamlLocalizableResourceKey[2], "value" => new BamlLocalizableResource[2], "string" => new string[2], "rank2" => new object[1,2], _ => Array.CreateInstance(typeof(object), [2], [1]) };
                if (kind == "typed") { if (arrayKind != "entry" && arrayKind != "null") return new { skipped = true }; d.CopyTo((DictionaryEntry[]?)a!, index); }
                else (kind == "keys" ? d.Keys : kind == "values" ? d.Values : (ICollection)d).CopyTo(a!, index);
                return new { items = a!.Cast<object?>().Select(Item).ToArray() };
            });
        }
        foreach (var mode in new[] { "typed", "dictionary", "enumerable" })
        foreach (var stage in new[] { "before", "item", "after", "reset" })
        foreach (var prop in new[] { "entry", "key", "value", "current", "typed-current" })
        {
            Record($"enum:{mode}:{stage}:{prop}", () => { var d = Filled(); IEnumerator e = mode == "typed" ? d.GetEnumerator() : mode == "dictionary" ? ((IDictionary)d).GetEnumerator() : ((IEnumerable)d).GetEnumerator(); if (stage != "before") e.MoveNext(); if (stage == "after") e.MoveNext(); if (stage == "reset") e.Reset(); var id = (IDictionaryEnumerator)e; return Item(prop switch { "typed-current" => ((BamlLocalizationDictionaryEnumerator)e).Current, "entry" => id.Entry, "key" => id.Key, "value" => id.Value, _ => e.Current }); });
        }
        foreach (var operation in new[] { "add", "replace", "remove", "remove-missing", "clear", "value-mutate", "duplicate" })
        foreach (var member in new[] { "current", "entry", "key", "value", "next", "reset" })
        foreach (var positioned in new[] { false, true })
        {
            Record($"mutation:{operation}:{member}:{positioned}", () => { var d = Filled(); var e = d.GetEnumerator(); if(positioned) e.MoveNext(); switch(operation) { case "add": d.Add(Key("b"), Value("two")); break; case "replace": d[Key("a")] = Value("two"); break; case "remove": d.Remove(Key("a")); break; case "remove-missing": d.Remove(Key("z")); break; case "clear": d.Clear(); break; case "value-mutate": d[Key("a")].Content = "mutated"; break; case "duplicate": try { d.Add(Key("a"), Value("two")); } catch(ArgumentException) {} break; } return member switch { "current" => Item(((IEnumerator)e).Current), "entry" => Item(e.Entry), "key" => Item(e.Key), "value" => Item(e.Value), "next" => e.MoveNext(), _ => Reset(e) }; });
        }
        foreach (var count in new[] { 0, 1, 2, 3 }) foreach (var length in new[] { 0, 1, 2, 3 }) foreach (var index in new[] { 0, 1, 2, 3 }) Record($"copy-bounds:{count}:{length}:{index}", () => { var d = new BamlLocalizationDictionary(); for(var i=0;i<count;i++) d.Add(Key(i.ToString()), Value(i.ToString())); var a = new DictionaryEntry[length]; d.CopyTo(a,index); return a.Select(x=>Item(x)).ToArray(); });
        Record("empty-enum", () => { var e = new BamlLocalizationDictionary().GetEnumerator(); return new { first = e.MoveNext(), second = e.MoveNext(), reset = Reset(e), again = e.MoveNext() }; });
        return JsonSerializer.Serialize(rows);
        void Record(string key, Func<object?> action) { try { rows.Add(new { key, result = action() }); } catch(Exception e) { rows.Add(new { key, failure = new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, e.Message } }); } }
    }
    static object? dMissing() => new BamlLocalizationDictionary()[Key("missing")];
    static object Reset(IEnumerator e) { e.Reset(); return "reset"; }
    static BamlLocalizableResourceKey Key(string uid) => new(uid, "Class", "Property");
    static BamlLocalizableResource Value(string content) => new(content, "comments", System.Windows.LocalizationCategory.Text, true, false);
    static BamlLocalizationDictionary Filled() { var d = new BamlLocalizationDictionary(); d.Add(Key("a"), Value("one")); return d; }
    static object State(BamlLocalizationDictionary d) => new { d.Count, d.IsFixedSize, d.IsReadOnly, ((ICollection)d).IsSynchronized, syncSelf = ReferenceEquals(d, ((ICollection)d).SyncRoot), syncStable = ReferenceEquals(((ICollection)d).SyncRoot, ((ICollection)d).SyncRoot), entries = d.Cast<DictionaryEntry>().Select(x => Item(x)).OrderBy(x => JsonSerializer.Serialize(x), StringComparer.Ordinal).ToArray() };
    static object View(ICollection c) => new { c.Count, c.IsSynchronized, syncStable = ReferenceEquals(c.SyncRoot, c.SyncRoot), entries = c.Cast<object>().Select(x => Item(x)).OrderBy(x => JsonSerializer.Serialize(x), StringComparer.Ordinal).ToArray() };
    static object? Item(object? value) => value switch { DictionaryEntry e => new { key = Item(e.Key), value = Item(e.Value) }, BamlLocalizableResourceKey k => new { k.Uid, k.ClassName, k.PropertyName, hash = k.GetHashCode() }, BamlLocalizableResource r => new { r.Content, r.Comments, category = (int)r.Category, r.Modifiable, r.Readable, hash = r.GetHashCode() }, _ => value };
}

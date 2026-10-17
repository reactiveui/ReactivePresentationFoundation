using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Converters;

public static class Scenarios
{
    static readonly Vector A = new(1.5, 2.5);
    static readonly Vector B = new(3, 4);
    public static string[] Run()
    {
        var rows = new List<string>();
        void Record(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + (action()?.ToString() ?? "null")); }
            catch (Exception error) { rows.Add(name + "=!" + error.GetType().Name); }
        }
        var c = new VectorCollection(new[] { A, B });
        IList list = c;
        ICollection collection = c;
        Record("count", () => c.Count);
        Record("sync", () => collection.IsSynchronized);
        Record("root", () => ReferenceEquals(collection.SyncRoot, c));
        Record("readonly", () => list.IsReadOnly);
        Record("fixed", () => list.IsFixedSize);
        Record("genericreadonly", () => ((ICollection<Vector>)c).IsReadOnly);
        Record("index", () => list[0]);
        Record("contains", () => c.Contains(A));
        Record("missing", () => c.Contains(default));
        Record("indexof", () => c.IndexOf(B));
        Record("typedlistcontains", () => list.Contains(A));
        Record("typedlistindex", () => list.IndexOf(B));
        Record("wrongcontains", () => list.Contains("x"));
        Record("wrongindex", () => list.IndexOf(null));
        Record("nulladd", () => list.Add(null));
        Record("wrongadd", () => list.Add(3));
        Record("wronginsert", () => { list.Insert(0, "x"); return null; });
        Record("nullset", () => { list[0] = null; return null; });
        Record("badget", () => c[-1]);
        Record("badset", () => { c[9] = A; return null; });
        Record("badinsert", () => { c.Insert(-1, A); return null; });
        Record("badremove", () => { c.RemoveAt(9); return null; });
        Record("nullcopy", () => { c.CopyTo(null!, 0); return null; });
        Record("negativecopy", () => { c.CopyTo(new Vector[4], -1); return null; });
        Record("shortcopy", () => { c.CopyTo(new Vector[1], 0); return null; });
        Record("copy", () => { var a = new Vector[3]; c.CopyTo(a, 1); return a[2]; });
        foreach (Array? a in new Array?[] { null, new Vector[1], new Vector[2,2], new string[2], new object[3], Array.CreateInstance(typeof(Vector), new[] { 3 }, new[] { 1 }) })
            Record("arraycopy", () => { collection.CopyTo(a!, 0); return "ok"; });
        Record("negativearraycopy", () => { collection.CopyTo(new Vector[4], -1); return null; });
        var e = c.GetEnumerator();
        Record("before", () => e.Current);
        Record("move", () => e.MoveNext());
        Record("current", () => ((IEnumerator)e).Current);
        c[0] = B;
        Record("cached", () => e.Current);
        Record("changedmove", () => e.MoveNext());
        Record("changedreset", () => { e.Reset(); return null; });
        e = c.GetEnumerator(); e.MoveNext(); e.Reset();
        Record("resetbefore", () => e.Current);
        while (e.MoveNext()) { }
        Record("after", () => e.Current);
        Record("afteragain", () => e.MoveNext());
        ((IDisposable)e).Dispose();
        var d = default(VectorCollection.Enumerator);
        Record("defaultcurrent", () => d.Current);
        Record("defaultmove", () => d.MoveNext());
        Record("defaultreset", () => { d.Reset(); return null; });
        Record("genericenum", () => ((IEnumerable<Vector>)c).GetEnumerator().MoveNext());
        Record("enum", () => ((IEnumerable)c).GetEnumerator().MoveNext());
        Record("add", () => list.Add(A)); list.Insert(0, A); list[0] = B;
        Record("removeabsent", () => c.Remove(default));
        Record("removepresent", () => c.Remove(A)); list.Remove(B); list.Remove(null); c.RemoveAt(0); c.Clear(); c.Clear();
        Record("empty", () => c.ToString());
        c.Add(A); c.Add(B);
        Record("format", () => ((IFormattable)c).ToString("F2", CultureInfo.GetCultureInfo("fr-FR")));
        Record("defaultformat", () => c.ToString());
        Record("customformat", () => c.ToString(CultureInfo.InvariantCulture));
        foreach (var parse in new string?[] { null, "", " \t\u2003", "1,2 3,4", "1 2,3 4", "1, 2", "1", ",1,2", "1,,2", "1,2,", "1 2, ", "1;2", "'1',2", "x,2", "NaN,Infinity", "-Infinity,1e300", "1\u20032" })
            Record("parse:" + parse, () => VectorCollection.Parse(parse!).ToString(CultureInfo.InvariantCulture));
        var converter = new VectorCollectionConverter();
        foreach (var t in new Type?[] { typeof(string), typeof(int), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor), null })
        { Record("canfrom", () => converter.CanConvertFrom(t!)); Record("canto", () => converter.CanConvertTo(t)); }
        foreach (var v in new object?[] { null, 2, "1,2" }) Record("convertfrom", () => converter.ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), v!));
        foreach (var v in new object?[] { null, 2, c })
            foreach (var t in new Type?[] { typeof(string), typeof(int), null }) Record("convertto", () => converter.ConvertTo(null, CultureInfo.GetCultureInfo("fr-FR"), v, t!));
        var serializer = new VectorCollectionValueSerializer();
        Record("serializerfrom", () => serializer.CanConvertFromString(null!, null));
        foreach (var v in new object?[] { null, 2, c })
        { Record("serializercan", () => serializer.CanConvertToString(v!, null)); Record("serializerto", () => serializer.ConvertToString(v!, null)); }
        Record("serializerparse", () => serializer.ConvertFromString("1,2", null));
        Record("serializernull", () => serializer.ConvertFromString(null!, null));
        foreach (var clone in new[] { c.Clone(), c.CloneCurrentValue(), (VectorCollection)c.GetAsFrozen(), (VectorCollection)c.GetCurrentValueAsFrozen() })
            Record("clone", () => clone.ToString(CultureInfo.InvariantCulture) + ":" + clone.IsFrozen);
        c.Freeze();
        Record("frozenreadonly", () => list.IsReadOnly);
        Record("frozenfixed", () => list.IsFixedSize);
        Record("frozengeneric", () => ((ICollection<Vector>)c).IsReadOnly);
        Record("frozensync", () => collection.IsSynchronized);
        Record("frozenadd", () => { c.Add(A); return null; });
        Record("frozenclear", () => { c.Clear(); return null; });
        Record("frozeninsert", () => { c.Insert(0,A); return null; });
        Record("frozenremove", () => c.Remove(default));
        Record("frozenremoveat", () => { c.RemoveAt(0); return null; });
        Record("frozenset", () => { c[0] = A; return null; });
        Record("frozenwrongremove", () => { list.Remove("x"); return null; });
        Record("clonefrozen", () => c.Clone().IsFrozen);
        Record("negativecapacity", () => new VectorCollection(-1).Count);
        Record("nullctor", () => new VectorCollection((IEnumerable<Vector>)null!).Count);
        Record("iteratorctor", () => new VectorCollection(Yield()).Count);
        return rows.ToArray();
    }
    static IEnumerable<Vector> Yield() { yield return A; yield return B; }
}

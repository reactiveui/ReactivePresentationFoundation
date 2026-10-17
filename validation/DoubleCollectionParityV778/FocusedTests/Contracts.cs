using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Converters;

public sealed class Contracts
{
    static void Require(bool value) { if (!value) throw new Exception("Contract failed"); }
    static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T exception) { return exception; }
        throw new Exception("Expected " + typeof(T));
    }
    [Test]
    public void ConstructorsAndMutations()
    {
        Require(new DoubleCollection().Count == 0);
        Require(new DoubleCollection(-1).Count == 0);
        Require(new DoubleCollection(10).Count == 0);
        Throws<ArgumentNullException>(() => new DoubleCollection((IEnumerable<double>)null!));
        var c = new DoubleCollection(Yield());
        Require(c.Count == 3 && c[0] == 1);
        var changes = 0; c.Changed += (_, _) => changes++;
        c.Add(4); c.Insert(0, 0); c[0] = -1;
        Require(c.Contains(4) && c.IndexOf(4) == 4);
        Require(c.Remove(4) && !c.Remove(99)); c.RemoveAt(0);
        Require(changes == 5 && c.Count == 3);
        c.Clear(); c.Clear(); Require(changes == 7);
        Throws<ArgumentOutOfRangeException>(() => c.Insert(-1, 0));
        Throws<ArgumentOutOfRangeException>(() => c.Insert(1, 0));
        Throws<ArgumentOutOfRangeException>(() => c.RemoveAt(0));
        Throws<ArgumentOutOfRangeException>(() => _ = c[0]);
        Throws<ArgumentOutOfRangeException>(() => c[0] = 1);
        var source = new double[] { 1, double.NaN, -0d };
        var copy = new DoubleCollection(source); source[0] = 9;
        Require(copy[0] == 1 && copy.Contains(double.NaN) && copy.IndexOf(double.NaN) == 1 && copy.Contains(0));
    }
    static IEnumerable<double> Yield() { yield return 1; yield return 2; yield return 3; }
    [Test]
    public void ListAndArrayContracts()
    {
        var c = new DoubleCollection(); IList l = c; ICollection ic = c;
        Require(!l.IsReadOnly && !l.IsFixedSize && ic.IsSynchronized && ReferenceEquals(ic.SyncRoot, c));
        Require(l.Add(1d) == 0); l.Insert(0, 2d); l[1] = 3d;
        Require((double)l[0]! == 2 && l.Contains(3d) && l.IndexOf(3d) == 1);
        foreach (var value in new object?[] { null, 1, "1" })
        {
            Require(!l.Contains(value) && l.IndexOf(value) == -1); l.Remove(value);
        }
        Throws<ArgumentNullException>(() => l.Add(null));
        Throws<ArgumentNullException>(() => l.Insert(0, null));
        Throws<ArgumentNullException>(() => l[0] = null);
        Throws<ArgumentException>(() => l.Add(1)); Throws<ArgumentException>(() => l.Insert(0, "1"));
        Throws<ArgumentException>(() => l[0] = 1);
        l.Remove(2d); Require(c.Count == 1); l.Remove(99d);
        var a = new double[3]; c.CopyTo(a, 1); Require(a[1] == 3);
        object[] objects = new object[3]; ic.CopyTo(objects, 2); Require((double)objects[2] == 3);
        Throws<ArgumentNullException>(() => c.CopyTo(null!, 0));
        Throws<ArgumentOutOfRangeException>(() => c.CopyTo(a, -1));
        Throws<ArgumentOutOfRangeException>(() => c.CopyTo(a, 3));
        Throws<ArgumentNullException>(() => ic.CopyTo(null!, 0));
        Throws<ArgumentOutOfRangeException>(() => ic.CopyTo(a, -1));
        Throws<ArgumentOutOfRangeException>(() => ic.CopyTo(a, 3));
        Throws<ArgumentException>(() => ic.CopyTo(new double[2, 2], 0));
        Throws<ArgumentException>(() => ic.CopyTo(new string[3], 0));
        c.Clear(); c.CopyTo(Array.Empty<double>(), 0); ic.CopyTo(Array.Empty<string>(), 0);
        var reentry = new DoubleCollection();
        reentry.Changed += (_, _) => { if (reentry.Count == 1) { reentry.Add(2); } };
        Require(((IList)reentry).Add(1d) == 0 && reentry.Count == 2);
    }
    [Test]
    public void EnumeratorsCacheCurrentAndValidateAdvance()
    {
        var c = new DoubleCollection(new double[] { 1, 2 }); var e = c.GetEnumerator();
        Throws<InvalidOperationException>(() => _ = e.Current);
        Require(e.MoveNext() && e.Current == 1); c[0] = 9;
        Require(e.Current == 1);
        Throws<InvalidOperationException>(() => e.MoveNext()); Throws<InvalidOperationException>(() => e.Reset());
        e = c.GetEnumerator(); Require(e.MoveNext() && e.Current == 9); Require(e.MoveNext() && e.Current == 2);
        Require(!e.MoveNext() && !e.MoveNext()); Throws<InvalidOperationException>(() => _ = e.Current);
        e.Reset(); Throws<InvalidOperationException>(() => _ = e.Current); Require(e.MoveNext());
        ((IDisposable)e).Dispose(); Require(e.Current == 9);
        var defaultEnumerator = default(DoubleCollection.Enumerator); Require(defaultEnumerator.Current == 0);
        Throws<NullReferenceException>(() => defaultEnumerator.MoveNext()); Throws<NullReferenceException>(() => defaultEnumerator.Reset());
        IEnumerator boxed = ((IEnumerable)c).GetEnumerator(); Throws<InvalidOperationException>(() => _ = boxed.Current);
        Require(boxed.MoveNext() && (double)boxed.Current == 9);
        using var generic = ((IEnumerable<double>)c).GetEnumerator(); Require(generic.MoveNext());
        var unchanged = c.GetEnumerator(); Require(!c.Remove(77)); Require(unchanged.MoveNext());
        var clear = c.GetEnumerator(); c.Clear(); Throws<InvalidOperationException>(() => clear.MoveNext());
        var empty = c.GetEnumerator(); Require(!empty.MoveNext()); empty.Reset();
    }
    [Test]
    public void FreezingCloningAndThreadAffinity()
    {
        var c = new DoubleCollection(new double[] { 1, 2 });
        foreach (var copy in new[] { c.Clone(), c.CloneCurrentValue(), (DoubleCollection)c.GetAsFrozen(), (DoubleCollection)c.GetCurrentValueAsFrozen() })
        {
            Require(copy.Count == 2 && copy[0] == 1 && !ReferenceEquals(copy, c));
            if (!copy.IsFrozen) { copy[0] = 5; Require(c[0] == 1); }
        }
        var errors = new List<Type>();
        var thread = new Thread(() =>
        {
            foreach (Action action in new Action[] { () => _ = c.Count, () => c.Add(3), () => _ = ((IList)c).IsReadOnly, () => _ = ((IList)c).IsFixedSize, () => _ = ((ICollection)c).IsSynchronized, () => _ = ((ICollection)c).SyncRoot })
            { try { action(); } catch (Exception error) { errors.Add(error.GetType()); } }
            ((IList)c).Remove("wrong"); Require(!((IList)c).Contains(null));
        });
        thread.Start(); thread.Join(); Require(errors.Count == 6 && errors.All(t => t == typeof(InvalidOperationException)));
        c.Freeze(); Require(c.IsFrozen && ((IList)c).IsReadOnly && ((IList)c).IsFixedSize && ((ICollection)c).IsSynchronized);
        foreach (Action action in new Action[] { () => c.Add(3), () => c.Insert(0, 3), () => c[0] = 3, () => c.Remove(99), () => c.RemoveAt(0), () => c.Clear() })
            Throws<InvalidOperationException>(action);
        ((IList)c).Remove(null); ((IList)c).Remove("wrong");
        Throws<ArgumentNullException>(() => ((IList)c).Add(null));
        Throws<ArgumentException>(() => ((IList)c).Add("wrong"));
        Require(!c.Clone().IsFrozen && !c.CloneCurrentValue().IsFrozen);
        Require(ReferenceEquals(c.GetAsFrozen(), c) && ReferenceEquals(c.GetCurrentValueAsFrozen(), c));
        Exception? failure = null;
        thread = new Thread(() => { try { Require(c.Count == 2 && c[0] == 1); Require(c.GetEnumerator().MoveNext()); } catch (Exception ex) { failure = ex; } });
        thread.Start(); thread.Join(); Require(failure is null);
    }
    [Test]
    public void ParserAndCulture()
    {
        foreach (var text in new string?[] { null, "", " \t\r\n\u2003" }) Require(DoubleCollection.Parse(text!).Count == 0);
        foreach (var text in new[] { "1 2", "1,2", "1 , 2", "1\u20032", "\t1, 2\r\n" })
        { var c = DoubleCollection.Parse(text); Require(c.Count == 2 && c[0] == 1 && c[1] == 2); }
        foreach (var text in new[] { ",", ",1", "1,", "1, ", "1,,2", "1, ,2" }) Throws<InvalidOperationException>(() => DoubleCollection.Parse(text));
        foreach (var text in new[] { "'1'", "1;2", "bad", "1x", "1.2.3" }) Throws<FormatException>(() => DoubleCollection.Parse(text));
        var special = DoubleCollection.Parse("NaN Infinity -Infinity 1e999 -0 1e-2");
        Require(double.IsNaN(special[0]) && double.IsPositiveInfinity(special[1]) && double.IsNegativeInfinity(special[2]) && double.IsInfinity(special[3]) && BitConverter.DoubleToInt64Bits(special[4]) < 0 && special[5] == .01);
        var values = new DoubleCollection(new double[] { 1.5, -2.75 });
        Require(values.ToString(CultureInfo.InvariantCulture) == "1.5 -2.75");
        Require(values.ToString(new CultureInfo("fr-FR")) == "1,5 -2,75");
        Require(((IFormattable)values).ToString("F1", CultureInfo.InvariantCulture) == "1.5 -2.8");
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = new CultureInfo("fr-FR"); Require(values.ToString() == "1,5 -2,75"); Require(values.ToString(null) == "1,5 -2,75"); Require(DoubleCollection.Parse("1.5")[0] == 1.5); }
        finally { CultureInfo.CurrentCulture = previous; }
        Require(new DoubleCollection().ToString() == "");
        Throws<FormatException>(() => ((IFormattable)values).ToString("Q", null));
    }
    [Test]
    public void ConverterAndSerializer()
    {
        var converter = new DoubleCollectionConverter();
        Require(TypeDescriptor.GetConverter(typeof(DoubleCollection)) is DoubleCollectionConverter);
        Require(converter.CanConvertFrom(typeof(string)) && !converter.CanConvertFrom(typeof(int)));
        Require(converter.CanConvertTo(typeof(string)) && !converter.CanConvertTo(typeof(int)));
        var c = (DoubleCollection)converter.ConvertFrom(null, new CultureInfo("fr-FR"), "1.5 2")!;
        Require(c[0] == 1.5 && (string)converter.ConvertTo(null, new CultureInfo("fr-FR"), c, typeof(string))! == "1,5 2");
        Throws<NotSupportedException>(() => converter.ConvertFrom(null!)); Throws<NotSupportedException>(() => converter.ConvertFrom(1));
        Throws<NotSupportedException>(() => converter.ConvertTo(c, typeof(int))); Throws<ArgumentNullException>(() => converter.ConvertTo(c, null!));
        Require((string)converter.ConvertTo(3, typeof(string))! == "3");
        var s = new DoubleCollectionValueSerializer(); Require(s.CanConvertFromString(null!, null!) && s.CanConvertToString(c, null!) && !s.CanConvertToString(1, null!));
        Require(s.ConvertToString(c, null!) == "1.5 2" && ((DoubleCollection)s.ConvertFromString("1,2", null!)).Count == 2);
        Throws<NotSupportedException>(() => s.ConvertFromString(null!, null!)); Throws<NotSupportedException>(() => s.ConvertToString(null!, null!));
        Require(DoubleCollectionReferenceCalls.Run() == "1.5 2.0 NaN");
    }
}

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

public static class DoubleCollectionReferenceCalls
{
    public static string Run()
    {
        var c = new DoubleCollection(new double[] { 1.5, 2, double.NaN });
        IList list = c;
        if (!list.Contains(double.NaN) || list.IndexOf(2d) != 1 || list.Add(4d) != 3) throw new Exception("IList");
        c.Insert(0, -1); c.RemoveAt(0); if (!c.Remove(4)) throw new Exception("Remove");
        double[] target = new double[5]; c.CopyTo(target, 1);
        var clone = c.Clone(); var current = c.CloneCurrentValue();
        var frozen = (DoubleCollection)c.GetAsFrozen(); var currentFrozen = (DoubleCollection)c.GetCurrentValueAsFrozen();
        if (!frozen.IsFrozen || !currentFrozen.IsFrozen || clone.IsFrozen || current.IsFrozen) throw new Exception("Clone");
        var e = c.GetEnumerator(); if (!e.MoveNext() || e.Current != 1.5) throw new Exception("Enumerator"); e.Reset();
        ((IDisposable)e).Dispose();
        var text = ((IFormattable)c).ToString("F1", CultureInfo.InvariantCulture);
        if (DoubleCollection.Parse("1.5,2").Count != 2) throw new Exception("Parse");
        var converter = new DoubleCollectionConverter();
        if (!converter.CanConvertFrom(typeof(string)) || !converter.CanConvertTo(typeof(string))) throw new Exception("Converter");
        return text;
    }
}

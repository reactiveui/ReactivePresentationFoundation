using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

public static class Contract
{
    public static int Run()
    {
        var converter = new DerivedConverter();
        IValueConverter contract = converter;
        IList values = converter.Values;
        Require(ReferenceEquals(values, converter.Values) && !ReferenceEquals(values, new AlternationConverter().Values));
        Require(!values.IsReadOnly && !values.IsFixedSize && !values.IsSynchronized && values.Count == 0);
        foreach (var input in new object?[] { null, 0, -1, int.MinValue, "0", 0L, 0U, false, DependencyProperty.UnsetValue })
        {
            Require(ReferenceEquals(contract.Convert(input, null, null, null), DependencyProperty.UnsetValue));
            Require((int)contract.ConvertBack(input, null, null, null) == -1);
        }

        var first = new object(); var second = new object(); var third = new object();
        values.Add(first); values.Add(second); values.Add(third);
        var inputs = new[] { 0, 1, 2, 3, 4, -1, -2, -3, -4, int.MinValue, int.MaxValue };
        var expected = new[] { first, second, third, first, second, third, second, first, third, second, second };
        for (var i = 0; i < inputs.Length; i++)
        {
            Require(ReferenceEquals(contract.Convert(inputs[i], typeof(void), new object(), CultureInfo.GetCultureInfo("ar-SA")), expected[i]));
        }

        foreach (var input in new object?[] { null, "0", 0L, 0U, (short)0, (byte)0, 0.0, 0.0m, false, new object(), DependencyProperty.UnsetValue })
            Require(ReferenceEquals(contract.Convert(input, null, null, null), DependencyProperty.UnsetValue));
        values.Clear(); values.Add(null); values.Add("same"); values.Add(new string(['s', 'a', 'm', 'e'])); values.Add(DependencyProperty.UnsetValue);
        Require(contract.Convert(0, null, null, null) is null);
        Require((int)contract.ConvertBack(null, null, null, null) == 0);
        Require((int)contract.ConvertBack(new string(['s', 'a', 'm', 'e']), typeof(void), new object(), CultureInfo.InvariantCulture) == 1);
        Require((int)contract.ConvertBack(DependencyProperty.UnsetValue, null, null, null) == 3);
        Require(ReferenceEquals(contract.Convert(-1, null, null, null), DependencyProperty.UnsetValue));
        values.RemoveAt(0); values.Insert(0, first); values[1] = second;
        Require(ReferenceEquals(contract.Convert(0, null, null, null), first));
        Require(ReferenceEquals(contract.Convert(1, null, null, null), second));
        values.Clear(); values.Add(first);
        foreach (var input in inputs) Require(ReferenceEquals(contract.Convert(input, null, null, null), first));
        values.Clear(); values.Add(new EqualValue()); values.Add(new EqualValue());
        Require((int)contract.ConvertBack(new EqualValue(), null, null, null) == 0);
        values.Clear(); values.Add(new ThrowingValue());
        try { contract.ConvertBack(first, null, null, null); throw new InvalidOperationException("Equality did not run."); }
        catch (ApplicationException) { }
        return 41;
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("AlternationConverter contract failed.");
    }

    private sealed class DerivedConverter : AlternationConverter;
    private sealed class EqualValue
    {
        public override bool Equals(object? other) => other is EqualValue;
        public override int GetHashCode() => 0;
    }
    private sealed class ThrowingValue
    {
        public override bool Equals(object? other) => throw new ApplicationException("Equality failure.");
        public override int GetHashCode() => 0;
    }
}

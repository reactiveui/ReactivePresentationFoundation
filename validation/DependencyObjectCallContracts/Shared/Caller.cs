using System.Windows;

namespace DependencyObjectCallContracts;

/// <summary>Uses unchanged canonical WPF named arguments.</summary>
public static class Caller
{
    /// <summary>Runs the canonical property and authorization-key overloads.</summary>
    /// <returns>The successful observation marker.</returns>
    public static int Run()
    {
        var target = new DependencyObject();
        var property = DependencyProperty.Register("NamedValue", typeof(int), typeof(Caller), new PropertyMetadata(1));
        target.SetValue(dp: property, value: 2);
        Require(Convert.ToInt32(target.GetValue(dp: property)) == 2);
        Require(Convert.ToInt32(target.ReadLocalValue(dp: property)) == 2);
        target.CoerceValue(dp: property);
        target.SetCurrentValue(dp: property, value: 3);
        Require(Convert.ToInt32(target.GetValue(dp: property)) == 3);
        target.ClearValue(dp: property);
        Require(ReferenceEquals(target.ReadLocalValue(dp: property), DependencyProperty.UnsetValue));
        Require(Convert.ToInt32(target.GetValue(dp: property)) == 1);

        var key = DependencyProperty.RegisterReadOnly("NamedReadOnlyValue", typeof(int), typeof(Caller), new PropertyMetadata(4));
        target.SetValue(key: key, value: 5);
        Require(Convert.ToInt32(target.GetValue(dp: key.DependencyProperty)) == 5);
        target.ClearValue(key: key);
        Require(Convert.ToInt32(target.GetValue(dp: key.DependencyProperty)) == 4);
        return 31;
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Canonical named-argument observation failed.");
        }
    }
}

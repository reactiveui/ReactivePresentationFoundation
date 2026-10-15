using System.Windows;

namespace PropertyCallbackContracts;

public static class Caller
{
    public static int Run()
    {
        var owner = new FrameworkElement();
        CoerceValueCallback coerce = Coerce;
        var direct = (int)coerce(d: owner, baseValue: 7);
        var explicitInvoke = (int)coerce.Invoke(d: owner, baseValue: 7);
        var property = DependencyProperty.Register("CallbackContract", typeof(int), typeof(Caller), new PropertyMetadata(0));
        var args = new DependencyPropertyChangedEventArgs(property, 7, 8);
        var calls = 0;
        PropertyChangedCallback changed = (d, e) =>
        {
            if (ReferenceEquals(d, owner) && ReferenceEquals(e.Property, property) && Equals(e.OldValue, 7) && Equals(e.NewValue, 8))
            {
                calls++;
            }
        };
        changed(d: owner, e: args);
        changed.Invoke(d: owner, e: args);
        changed(null, args);
        return direct == 8 && explicitInvoke == 8 && calls == 2 ? 31 : 0;
    }

    private static object Coerce(DependencyObject d, object baseValue) => (int)baseValue + 1;
}

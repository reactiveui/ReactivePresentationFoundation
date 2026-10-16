using System.Runtime.CompilerServices;
using System.Windows;

namespace DependencyObjectNextFoundation;

public static class Caller
{
    public static int Control()
    {
        var element = new FrameworkElement();
        element.VerifyAccess();
        var owner = new Owner();
        owner.SetValue(dp: Owner.ValueProperty, value: 40);
        return (int)owner.GetValue(dp: Owner.ValueProperty) == 40 &&
            (int)owner.ReadLocalValue(dp: Owner.ValueProperty) == 40 ? 31 : 0;
    }

    public static int InvalidateEffectiveValue()
    {
        if (Control() != 31) return 0;
        var owner = new Owner();
        owner.SetValue(dp: Owner.ValueProperty, value: 40);
        owner.Ceiling = 20;
        Invalidate(owner, Owner.ValueProperty);
        return (int)owner.GetValue(dp: Owner.ValueProperty) == 20 &&
            (int)owner.ReadLocalValue(dp: Owner.ValueProperty) == 40 ? 31 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Invalidate(DependencyObject owner, DependencyProperty property) => owner.InvalidateProperty(dp: property);

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "MeasuredValue", typeof(int), typeof(Owner), new PropertyMetadata(10, Changed,
                (d, baseValue) => Math.Min((int)baseValue, ((Owner)d).Ceiling)));

        public int Ceiling { get; set; } = 100;

        private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e) { }
    }
}

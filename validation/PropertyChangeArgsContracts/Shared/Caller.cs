using System.Windows;

namespace PropertyChangeArgsContracts;

public static class Caller
{
    public static int Run()
    {
        var property = FrameworkElement.DataContextProperty;
        var args = new DependencyPropertyChangedEventArgs(property: property, oldValue: 7, newValue: 8);
        return (int)args.OldValue == 7 && (int)args.NewValue == 8 && ReferenceEquals(args.Property, property) ? 31 : 0;
    }

    public static DependencyPropertyChangedEventArgs ConstructorInputs() => new(property: null, oldValue: null, newValue: null);

    public static bool EqualityInput(DependencyPropertyChangedEventArgs args) => args.Equals(obj: null);

    public static DependencyProperty ReadProperty(DependencyPropertyChangedEventArgs args) => args.Property;
}

#nullable enable
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

/// <summary>Unmodified WPF source shared by the reference and actual SDK builds.</summary>
public static class DependencyObjectSerializationCalls
{
    private static object? _sink;

    public static int ExistingLocalSnapshot()
    {
        var property = DependencyProperty.Register("Existing", typeof(object), typeof(DependencyObject));
        var owner = new DependencyObject();
        owner.SetValue(property, null);
        var entries = owner.GetLocalValueEnumerator();
        return entries.Count == 1 && entries.MoveNext() && ReferenceEquals(entries.Current.Property, property) && entries.Current.Value is null ? 31 : 1;
    }

    public static int BaseLocalSerialization()
    {
        var property = DependencyProperty.Register("Stored", typeof(object), typeof(Owner));
        var owner = new Owner();
        if (owner.Query(property)) return 1;
        owner.SetValue(property, null);
        if (!owner.Query(property)) return 1;
        owner.ClearValue(property);
        if (owner.Query(property)) return 1;
        owner.SetValue(property, new object());
        return owner.Query(property) ? 31 : 1;
    }

    public static int OverrideDispatch()
    {
        var property = DependencyProperty.Register("Overridden", typeof(int), typeof(OverridingOwner));
        var owner = new OverridingOwner();
        owner.SetValue(property, 0);
        return owner.QueryOverride(property) && owner.Calls == 1 ? 31 : 1;
    }

    public static int BindingOrigins()
    {
        var owner = new Element();
        var property = FrameworkElement.WidthProperty;
        _ = BindingOperations.SetBinding(owner, property, new Binding("Value") { Source = new Source(), Converter = new UnsetConverter() });
        var attached = owner.Query(property);
        BindingOperations.ClearBinding(owner, property);
        return attached && !owner.Query(property) ? 31 : 1;
    }

    public static int DynamicResourceOrigin()
    {
        var owner = new Element();
        owner.SetResourceReference(FrameworkElement.WidthProperty, "missing");
        var attached = owner.Query(FrameworkElement.WidthProperty);
        owner.ClearValue(FrameworkElement.WidthProperty);
        return attached && !owner.Query(FrameworkElement.WidthProperty) ? 31 : 1;
    }

    public static object Measure(string name)
    {
        var property = DependencyProperty.Register("Observed", typeof(int), typeof(Owner));
        var owner = new Owner();
        owner.SetValue(property, 0);
        Action operation = name switch
        {
            "construction" => () => _sink = new DependencyObject(),
            "get-value" => () => _sink = owner.GetValue(property),
            "enumeration" => () => { var entries = owner.GetLocalValueEnumerator(); if (entries.Count != 1) throw new InvalidOperationException(); _sink = owner; },
            "serialization" => () => _sink = owner.Query(property) ? owner : null,
            "allocation-control" => () => _sink = new byte[4096],
            _ => throw new ArgumentException("Unknown measurement.", nameof(name)),
        };
        for (var index = 0; index < 128; index++) operation();
        const int Iterations = 4096;
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Iterations; index++) operation();
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations = Iterations, bytes, bytesPerOperation = bytes / (double)Iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null };
    }

    private class Owner : DependencyObject
    {
        public bool Query(DependencyProperty? property) => base.ShouldSerializeProperty(dp: property);
    }

    private sealed class OverridingOwner : Owner
    {
        public int Calls { get; private set; }
        public bool QueryOverride(DependencyProperty property) => ShouldSerializeProperty(dp: property);
        protected override bool ShouldSerializeProperty(DependencyProperty dp)
        {
            Calls++;
            return base.ShouldSerializeProperty(dp);
        }
    }

    private sealed class Element : FrameworkElement
    {
        public bool Query(DependencyProperty? property) => base.ShouldSerializeProperty(dp: property);
    }

    private sealed class Source
    {
        public double Value { get; } = 11d;
    }

    private sealed class UnsetConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => DependencyProperty.UnsetValue;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => DependencyProperty.UnsetValue;
    }
}

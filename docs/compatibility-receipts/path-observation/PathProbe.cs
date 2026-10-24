using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;

internal static class Program
{
    private static int Main()
    {
        var source = new Node();
        source.SetValue(Node.ValueProperty, "first");
        var target = new Probe();
        var expression = (BindingExpression)BindingOperations.SetBinding(target, Probe.ValueProperty,
            new Binding { Source = source, Path = new PropertyPath(Node.ValueProperty), Mode = BindingMode.OneWay });
        RequireValue(target, "first");
        if (expression.ResolvedSourcePropertyName != "Value") return 1;
        source.SetValue(Node.ValueProperty, "second");
        RequireValue(target, "second");
        BindingOperations.ClearBinding(target, Probe.ValueProperty);
        source.SetValue(Node.ValueProperty, "third");
        RequireValue(target, null);

        var clr = new ClrNode { Value = 7 };
        var property = typeof(ClrNode).GetProperty(nameof(ClrNode.Value))!;
        _ = BindingOperations.SetBinding(target, Probe.ValueProperty,
            new Binding { Source = clr, Path = new PropertyPath(property), Mode = BindingMode.OneWay });
        RequireValue(target, 7);
        clr.Value = 9;
        RequireValue(target, 9);
        BindingOperations.ClearBinding(target, Probe.ValueProperty);

        var descriptorSource = new DescriptorNode { Value = "descriptor-first" };
        var descriptor = new ValueDescriptor();
        _ = BindingOperations.SetBinding(target, Probe.ValueProperty,
            new Binding { Source = descriptorSource, Path = new PropertyPath(descriptor), Mode = BindingMode.OneWay });
        RequireValue(target, "descriptor-first");
        descriptor.SetValue(descriptorSource, "descriptor-second");
        RequireValue(target, "descriptor-second");
        BindingOperations.ClearBinding(target, Probe.ValueProperty);
        if (descriptor.Subscribers != 0) return 8;
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        GC.KeepAlive(target);
        Console.WriteLine("Exact DP, PropertyInfo and PropertyDescriptor reads, live updates and retirement passed.");
        return 0;
    }

    private static void RequireValue(Probe target, object? expected)
    {
        if (!Equals(target.Value, expected)) throw new InvalidOperationException("Unexpected bound value.");
    }

    private sealed class Node : DependencyObject
    {
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(Node));
    }

    private sealed class Probe : Freezable
    {
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(Probe));
        internal object? Value => GetValue(ValueProperty);
        protected override Freezable CreateInstanceCore() => new Probe();
    }

    private sealed class ClrNode : INotifyPropertyChanged
    {
        private int _value;
        public event PropertyChangedEventHandler? PropertyChanged;
        public int Value
        {
            get => _value;
            set { _value = value; PropertyChanged?.Invoke(this, new(nameof(Value))); }
        }
    }

    private sealed class DescriptorNode
    {
        internal string Value = string.Empty;
    }

    private sealed class ValueDescriptor() : PropertyDescriptor("DescriptorValue", [])
    {
        private EventHandler? _changed;
        internal int Subscribers { get; private set; }
        public override Type ComponentType => typeof(DescriptorNode);
        public override Type PropertyType => typeof(string);
        public override bool IsReadOnly => false;
        public override bool SupportsChangeEvents => true;
        public override object GetValue(object? component) => ((DescriptorNode)component!).Value;
        public override void SetValue(object? component, object? value)
        {
            ((DescriptorNode)component!).Value = (string)value!;
            _changed?.Invoke(component, EventArgs.Empty);
        }
        public override void AddValueChanged(object component, EventHandler handler) { Subscribers++; _changed += handler; }
        public override void RemoveValueChanged(object component, EventHandler handler) { Subscribers--; _changed -= handler; }
        public override bool CanResetValue(object component) => false;
        public override void ResetValue(object component) { }
        public override bool ShouldSerializeValue(object component) => false;
    }
}

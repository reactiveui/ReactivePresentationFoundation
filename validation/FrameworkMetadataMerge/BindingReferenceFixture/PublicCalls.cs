using System.ComponentModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;

namespace FrameworkMetadataBindingFixture;

/// <summary>Uses only previously available canonical APIs to test the NotDataBindable bit operationally.</summary>
public static class Entry
{
    /// <summary>Requires rejection before expression-owned source access or subscription, without prescribing its exception class.</summary>
    public static int ProbeBlockedBinding()
    {
        var property = DependencyProperty.Register("BlockedBinding", typeof(int), typeof(Target), new FrameworkPropertyMetadata(0, (FrameworkPropertyMetadataOptions)128));
        var target = new Target();
        var source = new ObservedSource();
        Exception? rejection = null;
        try
        {
            _ = target.SetBinding(property, new Binding("Value") { Source = source });
        }
        catch (Exception exception)
        {
            rejection = exception;
        }

        var value = target.GetValue(property);
        var passed = rejection is not null && rejection is not TypeLoadException && rejection is not MissingMethodException && rejection is not MissingFieldException && source.GetterCalls == 0 && source.SubscriptionAdds == 0 && source.SubscriptionRemoves == 0 && Equals(value, 0);
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "RPF atomic binding rejection; exact exception class/timing is not a Microsoft runtime observation.", passed, rejectionType = rejection?.GetType().FullName, source.GetterCalls, source.SubscriptionAdds, source.SubscriptionRemoves, value }));
        return passed ? 31 : 1;
    }

    /// <summary>Proves the same genuine source and path actually bind and update when the bit is absent.</summary>
    public static int ProbeAllowedBindingControl()
    {
        var property = DependencyProperty.Register("AllowedBinding", typeof(int), typeof(Target), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.None));
        var target = new Target();
        var source = new ObservedSource();
        _ = target.SetBinding(property, new Binding("Value") { Source = source });
        var initial = target.GetValue(property);
        source.ChangeValue(9);
        var updated = target.GetValue(property);
        var passed = Equals(initial, 7) && Equals(updated, 9) && source.GetterCalls > 0 && source.SubscriptionAdds > 0;
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Matched existing-API allowed binding control.", passed, initial, updated, source.GetterCalls, source.SubscriptionAdds, source.SubscriptionRemoves }));
        return passed ? 31 : 1;
    }

    private sealed class Target : FrameworkElement;

    private sealed class ObservedSource : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _changed;
        private int _value = 7;

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                SubscriptionAdds++;
                _changed += value;
            }

            remove
            {
                SubscriptionRemoves++;
                _changed -= value;
            }
        }

        public int Value
        {
            get
            {
                GetterCalls++;
                return _value;
            }
        }

        internal int GetterCalls { get; private set; }
        internal int SubscriptionAdds { get; private set; }
        internal int SubscriptionRemoves { get; private set; }

        internal void ChangeValue(int value)
        {
            _value = value;
            _changed?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }
}

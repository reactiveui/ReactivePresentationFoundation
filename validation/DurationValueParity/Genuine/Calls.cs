using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;
namespace DurationValueParity.Genuine;
public static class Calls
{
    public static void Execute()
    {
        Duration first = TimeSpan.FromTicks(7);
        var second = new Duration(TimeSpan.FromTicks(13));
        var converter = new DurationConverter();
        if (first.Add(second).TimeSpan.Ticks != 20 || second.Subtract(first).TimeSpan.Ticks != 6 || Duration.Plus(first) != +first || Duration.Compare(first, second) != -1 || !Duration.Equals(first, first) || first.Equals((object)second)) throw new InvalidOperationException("Arithmetic caller");
        if (!(first < second && second > first && first <= second && second >= first && first == +first && first != second)) throw new InvalidOperationException("Operators caller");
        if (Duration.Automatic.HasTimeSpan || Duration.Forever.HasTimeSpan || first.ToString() != "00:00:00.0000007" || first.GetHashCode() != 7) throw new InvalidOperationException("Values caller");
        if (!converter.CanConvertFrom(null, typeof(string)) || !converter.CanConvertTo(null, typeof(InstanceDescriptor))) throw new InvalidOperationException("Capabilities caller");
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, first, typeof(InstanceDescriptor))!;
        if (!first.Equals((Duration)descriptor.Invoke()!) || (Duration)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "Forever")! != Duration.Forever) throw new InvalidOperationException("Converter caller");
        if (TypeDescriptor.GetConverter(typeof(Duration)).GetType() != typeof(DurationConverter)) throw new InvalidOperationException("Attribute caller");
    }
}

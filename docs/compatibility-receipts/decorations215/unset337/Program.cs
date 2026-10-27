using System; using System.Reflection; using System.Windows;
static class Program
{
 [STAThread] static void Main(){var field=typeof(DependencyProperty).GetField("UnsetValue",BindingFlags.Public|BindingFlags.Static)!;var value=DependencyProperty.UnsetValue;Console.WriteLine($"field;type={field.FieldType.FullName};readonly={field.IsInitOnly};static={field.IsStatic}");Console.WriteLine($"sentinel;text={value};self={ReferenceEquals(value,DependencyProperty.UnsetValue)};equalsSelf={value.Equals(value)};equalsObject={value.Equals(new object())}");var owner=new DependencyObject();Console.WriteLine($"missing;same={ReferenceEquals(owner.ReadLocalValue(Probe.ValueProperty),value)};text={owner.ReadLocalValue(Probe.ValueProperty)}");owner.SetValue(Probe.ValueProperty,"local");owner.ClearValue(Probe.ValueProperty);Console.WriteLine($"cleared;same={ReferenceEquals(owner.ReadLocalValue(Probe.ValueProperty),value)};text={owner.ReadLocalValue(Probe.ValueProperty)}");}
 sealed class Probe:DependencyObject{public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(string),typeof(Probe),new PropertyMetadata("default"));}
}

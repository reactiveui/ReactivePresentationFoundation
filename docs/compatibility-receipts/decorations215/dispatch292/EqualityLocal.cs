using System.Windows;
var a=new Probe();a.SetValue(Probe.ValueProperty,"A");a.SetValue(Probe.ValueProperty,"B");var first=a.Last;
var snapshot=new DependencyPropertyChangedEventArgs(first.Property,first.OldValue,first.NewValue);
Console.WriteLine($"actual-public={first.Equals(snapshot)}/copy={first.Equals(a.Last)}");
a.SetValue(Probe.ValueProperty,"A");a.SetValue(Probe.ValueProperty,"B");Console.WriteLine($"actual-repeat={first.Equals(a.Last)}");
a.SetValue(Probe.ValueProperty,"A");a.SetCurrentValue(Probe.ValueProperty,"B");Console.WriteLine($"actual-current={first.Equals(a.Last)}");
var b=new Derived();b.SetValue(Probe.ValueProperty,"B");Console.WriteLine($"actual-derived={first.Equals(b.Last)}");
Console.WriteLine($"public-public={snapshot.Equals(new DependencyPropertyChangedEventArgs(first.Property,first.OldValue,first.NewValue))}");
class Probe:DependencyObject{
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(string),typeof(Probe),new PropertyMetadata("A",static(d,e)=>{}));
 public DependencyPropertyChangedEventArgs Last;
 protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){Last=e;base.OnPropertyChanged(e);}
}
class Derived:Probe{static Derived(){ValueProperty.OverrideMetadata(typeof(Derived),new PropertyMetadata("A"));}}

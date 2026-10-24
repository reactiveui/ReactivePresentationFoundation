using System.Windows;
Probe.Log=Console.WriteLine;
var a=new Probe();var b=new Derived();
a.SetValue(Probe.ValueProperty,"A");
Console.WriteLine("replay-A-to-B");
b.Replay(a.Last);
Console.WriteLine("public-to-B");
b.Replay(new(Probe.ValueProperty,"x","y"));
Console.WriteLine("actual-B");
b.SetValue(Probe.ValueProperty,"B");
Console.WriteLine("replay-B-to-A");
a.Replay(b.Last);
Console.WriteLine("default-args");
try{a.Replay(default);Console.WriteLine("ok");}catch(Exception e){Console.WriteLine(e.GetType().Name);}
class Probe:DependencyObject {
 public static Action<string>? Log;
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(string),typeof(Probe),new PropertyMetadata("old",static(d,e)=>Log?.Invoke($"base-metadata/{d.GetType().Name}/{e.OldValue}>{e.NewValue}")));
 public DependencyPropertyChangedEventArgs Last;
 protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){Last=e;Log?.Invoke("override-before");base.OnPropertyChanged(e);Log?.Invoke("override-after");}
 public void Replay(DependencyPropertyChangedEventArgs e)=>base.OnPropertyChanged(e);
}
class Derived:Probe{static Derived(){ValueProperty.OverrideMetadata(typeof(Derived),new PropertyMetadata("old",static(d,e)=>Log?.Invoke($"derived-metadata/{d.GetType().Name}/{e.OldValue}>{e.NewValue}")));}}

using System.Windows;
Probe p=new();p.SetValue(Probe.ValueProperty,"old");
p.Callback=value=>{Console.WriteLine($"coerce/read/{p.GetValue(Probe.ValueProperty)}");return value;};
p.SetCurrentValue(Probe.ValueProperty,"first");Console.WriteLine($"after/read/{p.GetValue(Probe.ValueProperty)}");
p.Callback=value=>{if(Equals(value,"outer")){p.SetCurrentValue(Probe.ValueProperty,"winner");Console.WriteLine($"coerce/nested/{p.GetValue(Probe.ValueProperty)}");}return value;};
p.SetCurrentValue(Probe.ValueProperty,"outer");Console.WriteLine($"after/nested/{p.GetValue(Probe.ValueProperty)}");
class Probe:DependencyObject{public Func<object,object>? Callback;public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(string),typeof(Probe),new PropertyMetadata("default",null,(d,v)=>((Probe)d).Callback?.Invoke(v)??v));}

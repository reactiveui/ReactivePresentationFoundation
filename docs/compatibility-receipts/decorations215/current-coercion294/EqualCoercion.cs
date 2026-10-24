using System.Windows;
foreach(var transform in new[]{false,true}) {
 var p=new Owner();p.Transform=transform;
 p.SetCurrentValue(Owner.ValueProperty,0);
 var source=DependencyPropertyHelper.GetValueSource(p,Owner.ValueProperty);
 Console.WriteLine($"default/{transform}/calls={p.Calls}/effective={p.GetValue(Owner.ValueProperty)}/current={source.IsCurrent}/coerced={source.IsCoerced}");
}
foreach(var current in new[]{false,true}){
 var p=new Owner();p.SetValue(Owner.ValueProperty,7);p.Calls=0;
 if(current)p.SetCurrentValue(Owner.ValueProperty,7);else p.SetValue(Owner.ValueProperty,7);
 var s=DependencyPropertyHelper.GetValueSource(p,Owner.ValueProperty);
 Console.WriteLine($"local/{current}/calls={p.Calls}/current={s.IsCurrent}/coerced={s.IsCoerced}");
}
class Owner:DependencyObject {
 public bool Transform;public int Calls;
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(Owner),new PropertyMetadata(0,null,static(d,v)=>{var p=(Owner)d;p.Calls++;return p.Transform?1:v;}));
}

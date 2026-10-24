using System.Windows;
foreach(var state in new[]{"default","local","default-current","local-current"})
foreach(var transform in new[]{false,true})
foreach(var input in new[]{0,3,7,8}) {
 var p=new Owner();
 if(state=="local")p.SetValue(Owner.ValueProperty,7);
 if(state=="local-current")p.SetValue(Owner.ValueProperty,3);
 if(state.EndsWith("-current",StringComparison.Ordinal))p.SetCurrentValue(Owner.ValueProperty,7);
 var old=p.GetValue(Owner.ValueProperty);
 p.Calls=0;p.Transform=transform;
 p.SetCurrentValue(Owner.ValueProperty,input);
 Print("set",state,transform,input,old,p);
 p.Calls=0;p.Transform=false;p.CoerceValue(Owner.ValueProperty);
 Print("recoerce",state,transform,input,old,p);
}
static void Print(string phase,string state,bool transform,int input,object old,Owner p){
 var s=DependencyPropertyHelper.GetValueSource(p,Owner.ValueProperty);
 var local=p.ReadLocalValue(Owner.ValueProperty);
 Console.WriteLine($"{phase}/{state}/{transform}/{input}/old={old}/value={p.GetValue(Owner.ValueProperty)}/base={s.BaseValueSource}/current={s.IsCurrent}/coerced={s.IsCoerced}/local={(ReferenceEquals(local,DependencyProperty.UnsetValue)?"UNSET":local)}/calls={p.Calls}");
}
class Owner:DependencyObject {
 public bool Transform;public int Calls;
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(Owner),new PropertyMetadata(0,null,static(d,v)=>{var p=(Owner)d;p.Calls++;return p.Transform?(int)v+1:v;}));
}

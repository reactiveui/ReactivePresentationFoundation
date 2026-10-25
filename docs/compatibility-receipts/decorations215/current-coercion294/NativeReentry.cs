using System.Windows;
foreach(var outer in new[]{false,true}) foreach(var inner in new[]{false,true}) {
 var p=new Owner(); p.SetValue(Owner.ValueProperty,3); p.Calls=0;
 p.Callback=v=>{ p.Callback=null; Write(p,inner,7); return v; }; Write(p,outer,8); Print($"reentry/{outer}/{inner}",p);
}
foreach(var prior in new[]{false,true}) foreach(var nested in new[]{false,true}) foreach(var throwing in new[]{false,true}) foreach(var outer in new[]{false,true}) {
 var p=new Owner();p.SetValue(Owner.ValueProperty,3);if(prior){p.Transform=true;p.SetCurrentValue(Owner.ValueProperty,7);p.Transform=false;}else p.SetCurrentValue(Owner.ValueProperty,7);p.Calls=0;
 p.Callback=v=>{p.Callback=null;if(nested)p.SetCurrentValue(Owner.ValueProperty,9);if(throwing)throw new InvalidOperationException();return DependencyProperty.UnsetValue;};
 try{Write(p,outer,8);}catch(InvalidOperationException){}
 Print($"failure/priorCoerced={prior}/nested={nested}/throw={throwing}/outerCurrent={outer}",p);
}
foreach(var current in new[]{false,true}){var raw=new Node();var accepted=new Node();var requested=new Node();var p=new Node();p.SetValue(Node.ChildProperty,raw);p.SetCurrentValue(Node.ChildProperty,accepted);p.Callback=()=>{p.Callback=null;p.Freeze();};if(current)p.SetCurrentValue(Node.ChildProperty,requested);else p.SetValue(Node.ChildProperty,requested);Console.WriteLine($"freeze/{current}/owner={p.IsFrozen}/raw={raw.IsFrozen}/accepted={accepted.IsFrozen}/requested={requested.IsFrozen}/effectiveRequested={ReferenceEquals(p.GetValue(Node.ChildProperty),requested)}/localRequested={ReferenceEquals(p.ReadLocalValue(Node.ChildProperty),requested)}");}
static void Write(Owner p,bool current,int value){if(current)p.SetCurrentValue(Owner.ValueProperty,value);else p.SetValue(Owner.ValueProperty,value);}
static void Print(string label,Owner p){var s=DependencyPropertyHelper.GetValueSource(p,Owner.ValueProperty);Console.WriteLine($"{label}/value={p.GetValue(Owner.ValueProperty)}/local={p.ReadLocalValue(Owner.ValueProperty)}/current={s.IsCurrent}/coerced={s.IsCoerced}/calls={p.Calls}");}
class Owner:DependencyObject{public int Calls;public bool Transform;public Func<object,object>? Callback;public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(Owner),new PropertyMetadata(0,null,static(d,v)=>{var p=(Owner)d;p.Calls++;return p.Callback?.Invoke(v)??(p.Transform?(int)v+1:v);}));}
class Node:Freezable{public Action? Callback;public static readonly DependencyProperty ChildProperty=DependencyProperty.Register("Child",typeof(Node),typeof(Node),new PropertyMetadata(null,null,static(d,v)=>{((Node)d).Callback?.Invoke();return v;}));protected override Freezable CreateInstanceCore()=>new Node();}

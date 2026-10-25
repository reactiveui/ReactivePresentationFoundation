using System.Windows;
foreach(var prior in new[]{false,true})foreach(var current in new[]{false,true})
{
    var p=new Owner();if(prior)p.SetValue(Owner.P,3);p.Events.Clear();
    p.Coercing=v=>{p.Coercing=null;p.SetValue(Owner.P,2);return v;};
    if(current)p.SetCurrentValue(Owner.P,1);else p.SetValue(Owner.P,1);
    Console.WriteLine($"prior={prior}/current={current}/events={string.Join(';',p.Events)}/effective={p.GetValue(Owner.P)}/local={p.ReadLocalValue(Owner.P)}");
}
foreach(var nestedCurrent in new[]{false,true})
{
    var p=new Owner();p.SetValue(Owner.P,1);p.SetCurrentValue(Owner.P,2);p.Events.Clear();
    var error=new InvalidOperationException();Exception? actual=null;
    p.Coercing=v=>{p.Coercing=_=>throw error;try{if(nestedCurrent)p.SetCurrentValue(Owner.P,3);else p.SetValue(Owner.P,3);}catch(Exception e){actual=e;}return 99;};
    p.CoerceValue(Owner.P);Console.WriteLine($"failedNestedCurrent={nestedCurrent}/events={string.Join(';',p.Events)}/effective={p.GetValue(Owner.P)}/local={p.ReadLocalValue(Owner.P)}/sameError={ReferenceEquals(error,actual)}");
    p.Coercing=null;p.CoerceValue(Owner.P);Console.WriteLine($"refresh={p.GetValue(Owner.P)}/local={p.ReadLocalValue(Owner.P)}");
}
{
    var p=new Owner();p.SetValue(Owner.P,1);p.Events.Clear();var failure=new InvalidOperationException("notification");Exception? nested=null;Exception? outer=null;p.ThrowingChange=failure;
    p.Coercing=v=>{p.Coercing=null;try{p.SetValue(Owner.P,2);}catch(Exception e){nested=e;}return 99;};
    try{p.CoerceValue(Owner.P);}catch(Exception e){outer=e;}
    Console.WriteLine($"notificationFailure/nestedSame={ReferenceEquals(nested,failure)}/outerSame={ReferenceEquals(outer,failure)}/events={string.Join(';',p.Events)}/effective={p.GetValue(Owner.P)}/local={p.ReadLocalValue(Owner.P)}");
}
class Owner:DependencyObject
{
    public Func<object,object>? Coercing;public List<string> Events=new();public Exception? ThrowingChange;
    public static readonly DependencyProperty P=DependencyProperty.Register("Value",typeof(int),typeof(Owner),new PropertyMetadata(0,(d,e)=>{var p=(Owner)d;p.Events.Add($"{e.OldValue}->{e.NewValue}");if(p.ThrowingChange is {} failure)throw failure;},(d,v)=>((Owner)d).Coercing?.Invoke(v)??v));
}

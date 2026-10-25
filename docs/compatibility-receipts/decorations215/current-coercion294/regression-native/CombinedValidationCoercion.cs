using System.Windows;
foreach (var outerCurrent in new[] { false, true })
foreach (var innerCurrent in new[] { false, true })
foreach (var mode in new[] { "identity", "unset", "throw" })
{
    Owner.Validating=null;
    var p=new Owner();p.SetValue(Owner.ValueProperty,3);p.SetCurrentValue(Owner.ValueProperty,7);p.Calls=0;
    Owner.Validating=v=>
    {
        if((int)v==8){Owner.Validating=null;Write(p,innerCurrent,9);}
        return true;
    };
    p.Coercing=v=>
    {
        if((int)v!=8)return v;
        if(mode=="throw")throw new InvalidOperationException("outer");
        return mode=="unset"?DependencyProperty.UnsetValue:v;
    };
    try{Write(p,outerCurrent,8);}catch(InvalidOperationException){}
    Owner.Validating=null;
    Print($"set/outerCurrent={outerCurrent}/innerCurrent={innerCurrent}/mode={mode}",p);
    p.Coercing=null;p.Calls=0;p.CoerceValue(Owner.ValueProperty);
    Print($"refresh/outerCurrent={outerCurrent}/innerCurrent={innerCurrent}/mode={mode}",p);
}
static void Write(Owner p,bool current,int value){if(current)p.SetCurrentValue(Owner.ValueProperty,value);else p.SetValue(Owner.ValueProperty,value);}
static void Print(string label,Owner p){var s=DependencyPropertyHelper.GetValueSource(p,Owner.ValueProperty);Console.WriteLine($"{label}/effective={p.GetValue(Owner.ValueProperty)}/local={p.ReadLocalValue(Owner.ValueProperty)}/current={s.IsCurrent}/coerced={s.IsCoerced}/calls={p.Calls}");}
class Owner:DependencyObject
{
    public static Func<object,bool>? Validating;
    public Func<object,object>? Coercing;
    public int Calls;
    public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(Owner),new PropertyMetadata(0,null,static(d,v)=>{var p=(Owner)d;p.Calls++;return p.Coercing?.Invoke(v)??v;}),static v=>Validating?.Invoke(v)??true);
}

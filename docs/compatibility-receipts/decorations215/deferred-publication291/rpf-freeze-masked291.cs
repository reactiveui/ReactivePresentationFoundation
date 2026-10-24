using System.Windows;
foreach(bool hasRaw in new[]{false,true}) {
 Node raw=new(){Value="raw"}, current=new(){Value="current"}, mask=new(){Value="mask"}, owner=new();
 if(hasRaw)owner.Child=raw;
 owner.Mask=mask;
 owner.SetCurrentValue(Node.ChildProperty,current);
 string V(Freezable x)=>((Node)x).Child?.Value??"NULL";
 var s=DependencyPropertyHelper.GetValueSource(owner,Node.ChildProperty);
 Console.WriteLine($"raw={hasRaw}/current={s.IsCurrent}/coerced={s.IsCoerced}/local={(owner.ReadLocalValue(Node.ChildProperty) is Node n?n.Value:"UNSET")}/serialize={owner.Serialize()}/clone={V(owner.Clone())}/cloneCurrent={V(owner.CloneCurrentValue())}/frozen={V(owner.GetAsFrozen())}/currentFrozen={V(owner.GetCurrentValueAsFrozen())}");
 owner.Freeze();
 Console.WriteLine($"raw={hasRaw}/rawFrozen={raw.IsFrozen}/requestedFrozen={current.IsFrozen}/maskFrozen={mask.IsFrozen}");
}
{
 Node raw=new(){Value="raw"}, current=new(){Value="current"}, owner=new();owner.Child=raw;
 owner.FreezeDuringCoerce=true;
 try {owner.SetCurrentValue(Node.ChildProperty,current);Console.WriteLine($"freezeInside/owner={owner.IsFrozen}/raw={raw.IsFrozen}/requested={current.IsFrozen}/effective={owner.Child?.Value}/local={(owner.ReadLocalValue(Node.ChildProperty) as Node)?.Value}");}
 catch(Exception e){Console.WriteLine($"freezeInside/exception={e.GetType().Name}/owner={owner.IsFrozen}/raw={raw.IsFrozen}/requested={current.IsFrozen}/effective={owner.Child?.Value}");}
}
{
 Node owner=new();owner.SetCurrentValue(Node.NumberProperty,0);
 foreach(var (label,node) in new[]{("owner",owner),("clone",owner.Clone()),("cloneCurrent",owner.CloneCurrentValue()),("frozen",owner.GetAsFrozen()),("currentFrozen",owner.GetCurrentValueAsFrozen())}) {
 var s=DependencyPropertyHelper.GetValueSource(node,Node.NumberProperty);
 Console.WriteLine($"equalDefault/{label}/local={node.ReadLocalValue(Node.NumberProperty)}/current={s.IsCurrent}/coerced={s.IsCoerced}/serialize={((Node)node).SerializeNumber()}");
 }
}
class Node:Freezable {
 public Node? Mask;public bool FreezeDuringCoerce;
 public bool Serialize()=>ShouldSerializeProperty(ChildProperty);public bool SerializeNumber()=>ShouldSerializeProperty(NumberProperty);
 public static readonly DependencyProperty NumberProperty=DependencyProperty.Register("Number",typeof(int),typeof(Node),new PropertyMetadata(0));
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(string),typeof(Node),new PropertyMetadata(""));
 public static readonly DependencyProperty ChildProperty=DependencyProperty.Register("Child",typeof(Node),typeof(Node),new PropertyMetadata(null,null,(d,v)=>{var node=(Node)d;if(node.FreezeDuringCoerce){node.FreezeDuringCoerce=false;node.Freeze();}return node.Mask??v;}));
 public string Value{get=>(string)GetValue(ValueProperty);set=>SetValue(ValueProperty,value);}
 public Node? Child{get=>(Node?)GetValue(ChildProperty);set=>SetValue(ChildProperty,value);}
 protected override Freezable CreateInstanceCore()=>new Node();
}



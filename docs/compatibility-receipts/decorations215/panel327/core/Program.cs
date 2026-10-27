using System;
using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public sealed class P : Panel
{
 public int Calls; public FrameworkElement? Logical; public Func<P,FrameworkElement,UIElementCollection>? Factory;
 public UIElementCollection IC => InternalChildren;
 public IEnumerator LC => LogicalChildren;
 public UIElementCollection Direct(FrameworkElement logicalParent) => base.CreateUIElementCollection(logicalParent);
 protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) { Calls++; Logical=logicalParent; return Factory is {} f ? f(this,logicalParent) : base.CreateUIElementCollection(logicalParent); }
}
public static class Program
{
 [STAThread] public static void Main()
 {
 const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
 var t=typeof(Panel);var ctor=t.GetConstructors(flags); var f=t.GetMethod("CreateUIElementCollection",flags)!;var g=t.GetProperty("InternalChildren",flags)!.GetMethod!;
 Console.WriteLine($"shape;{t.IsAbstract};{t.GetConstructors().Length};{ctor.Length};{ctor[0].IsFamily};{ctor[0].GetParameters().Length};{f.IsFamily};{f.IsVirtual};{f.GetParameters()[0].Name};{g.IsFamilyOrAssembly};{g.IsVirtual}");
 var p=new P();var cursor=p.LC;string error="none";try{_=cursor.Current;}catch(Exception e){error=e.GetType().Name;}Console.WriteLine($"lazy;{p.Calls};{cursor.MoveNext()};{error};{VisualTreeHelper.GetChildrenCount(p)}");
 var c=p.Children;var child=new Border();c.Add(child);cursor=p.LC;var moved=cursor.MoveNext(); Console.WriteLine($"cache;{p.Calls};{ReferenceEquals(p.Logical,p)};{ReferenceEquals(c,p.IC)};{ReferenceEquals(child.Parent,p)};{moved};{ReferenceEquals(cursor.Current,child)};{cursor.MoveNext()}");
 var direct=p.Direct(null!);Console.WriteLine($"direct;{!ReferenceEquals(direct,c)};{direct.Count};{c.Count};{p.Calls}");
 var other=new Border();var custom=new P();var supplied=new UIElementCollection(custom,other);custom.Factory=(_,_)=>supplied;var next=new Border();custom.Children.Add(next);Console.WriteLine($"custom;{ReferenceEquals(custom.Children,supplied)};{ReferenceEquals(next.Parent,other)};{ReferenceEquals(VisualTreeHelper.GetParent(next),custom)}");
 var nil=new P{Factory=(_,_)=>null!};Console.WriteLine($"null;{nil.Children is null};{nil.IC is null};{nil.LC.MoveNext()};{nil.Calls}");
 var expected=new InvalidOperationException("factory");var throwing=new P{Factory=(_,_)=>throw expected};Exception? actual=null;try{_=throwing.Children;}catch(Exception e){actual=e;}throwing.Factory=null;Console.WriteLine($"throw;{ReferenceEquals(expected,actual)};{throwing.Children.Count};{throwing.Calls}");
 UIElementCollection? inner=null;var re=new P{Factory=(owner,logical)=>{if(owner.Calls==1)inner=owner.Children;return owner.Direct(logical);}};var outer=re.Children;Console.WriteLine($"reentry;{re.Calls};{ReferenceEquals(outer,re.Children)};{inner is not null&&!ReferenceEquals(inner,outer)}");
 }
}

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public static class Program
{
 [STAThread]public static void Main()
 {
 var rawOwner=new RawPanel();var raw=new DrawingVisual();rawOwner.Own(raw);Console.WriteLine($"raw-only;{VisualTreeHelper.GetChildrenCount(rawOwner)};{VisualTreeHelper.GetParent(raw)==rawOwner}");try{VisualTreeHelper.GetChild(rawOwner,0);}catch(Exception e){Console.WriteLine("raw-child-error;"+e.GetType().Name+":"+(e as ArgumentException)?.ParamName);}
 var panelType=typeof(Panel);foreach(string name in new[]{"GetVisualChild","get_VisualChildrenCount"}){var m=panelType.GetMethod(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly)!;Console.WriteLine($"panel-shape;{m.Name};{m.Attributes};{m.ReturnType}");}
 var emptyPanel=new StackPanel();foreach(int i in new[]{-1,0,1}){string result="ok";try{VisualTreeHelper.GetChild(emptyPanel,i);}catch(Exception e){result=e.GetType().Name+":"+(e as ArgumentException)?.ParamName;}Console.WriteLine($"empty-child;{i};{result}");}
 var method=typeof(UIElementCollection).GetMethod("RemoveRange")!;Console.WriteLine($"shape;{method.ReturnType};{method.IsVirtual};{method.IsFinal};{string.Join(",",System.Linq.Enumerable.Select(method.GetParameters(),p=>p.Name))}");
 foreach(var pair in new[]{(-1,0),(-1,1),(0,-1),(4,0),(4,1),(3,0),(3,1),(2,20),(1,int.MaxValue),(0,0),(1,1)})
 {
 var owner=new StackPanel();for(int i=0;i<3;i++)owner.Children.Add(new Border());var result="ok";try{owner.Children.RemoveRange(pair.Item1,pair.Item2);}catch(Exception e){result=e.GetType().Name+":"+(e as ArgumentException)?.ParamName;}Console.WriteLine($"boundary;{pair.Item1};{pair.Item2};{result};{owner.Children.Count}");
 }
 var foreignOwner=new StackPanel();string? foreign=null;var thread=new System.Threading.Thread(()=>{try{foreignOwner.Children.RemoveRange(-1,0);foreign="ok";}catch(Exception e){foreign=e.GetType().Name;}});thread.Start();if(!thread.Join(TimeSpan.FromSeconds(10)))throw new TimeoutException();Console.WriteLine("foreign-noop;"+foreign);
 foreach(int mode in new[]{0,1,2})
 {
 var p=new StackPanel();var a=new Child("a",p);var b=new Child("b",p);var c=new Child("c",p);p.Children.Add(a);p.Children.Add(b);p.Children.Add(c);Child.Observe=true;Child.Fail=mode==1;Child.Append=mode==2;
 string result="ok";try{p.Children.RemoveRange(0,2);}catch(Exception e){result=e.GetType().Name+":"+e.Message;}
 Child.Observe=false;
 Console.WriteLine($"after;{mode};{result};{p.Children.Count};{a.Parent is null};{b.Parent is null};{VisualTreeHelper.GetParent(a) is null};{VisualTreeHelper.GetParent(b) is null}");p.Children.Add(new Border());Console.WriteLine($"append-after;{mode};{p.Children.Count}");Console.WriteLine($"tree-count;{mode};{VisualTreeHelper.GetChildrenCount(p)}");for(int i=0;i<p.Children.Count;i++)Console.WriteLine($"tree-slot;{mode};{i};{VisualTreeHelper.GetChild(p,i) is null};{ReferenceEquals(VisualTreeHelper.GetChild(p,i),p.Children[i])}");
 }
 }
}
public class Child:Border
{
 public static bool Observe,Fail,Append;private readonly string name;private readonly StackPanel owner;
 public Child(string n,StackPanel p){name=n;owner=p;}
 protected override void OnVisualParentChanged(DependencyObject oldParent)
 {
 base.OnVisualParentChanged(oldParent);if(!Observe)return;
 string slots="";for(int i=0;i<owner.Children.Count;i++){var child=owner.Children[i];slots+=(child as Child)?.name??"null";}
 Console.WriteLine($"callback;{name};{owner.Children.Count};{Parent is null};{VisualTreeHelper.GetParent(this) is null};{slots};{owner.Children.Contains(this)}");if(Append){Append=false;owner.Children.Add(new Border());}if(Fail)throw new InvalidOperationException("range failure");
 }
}
public class RawPanel:Panel{public void Own(Visual child)=>AddVisualChild(child);}

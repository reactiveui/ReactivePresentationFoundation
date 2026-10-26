using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public static class Program
{
 [STAThread]public static void Main()
 {
 foreach(bool untyped in new[]{false,true})
 {
 var p=new StackPanel();var child=new Border();var sibling=new Border();int nested=-1;child.Initialized+=(_,_)=>{Console.WriteLine($"nested-init;{untyped};{p.Children.Count};{child.Parent==p};{VisualTreeHelper.GetParent(child) is null}");nested=Add(p.Children,sibling,untyped);};int index=Add(p.Children,child,untyped);Console.WriteLine($"nested;{untyped};{index};{nested};{p.Children.Count};{ReferenceEquals(p.Children[0],sibling)};{ReferenceEquals(p.Children[1],child)}");
 var first=new StackPanel();var second=new StackPanel();var moving=new Border();moving.Initialized+=(_,_)=>{first.Children.RemoveAt(0);Add(second.Children,moving,untyped);};Console.WriteLine($"removeat-reparent;{untyped};{Capture(()=>Add(first.Children,moving,untyped))};{first.Children.Count};{second.Children.Count};{moving.Parent==first};{VisualTreeHelper.GetParent(moving) is null};{moving.IsInitialized}");
 var failedOwner=new StackPanel();var failed=new Border();failed.Initialized+=(_,_)=>throw new InvalidOperationException("init failure");Console.WriteLine($"throw-init;{untyped};{Capture(()=>Add(failedOwner.Children,failed,untyped))};{failedOwner.Children.Count};{failed.Parent==failedOwner};{VisualTreeHelper.GetParent(failed) is null};{failed.IsInitialized}");Console.WriteLine($"after-throw-index;{untyped};{Add(failedOwner.Children,new Border(),untyped)}");
 var empty=new StackPanel().Children;Console.WriteLine($"null-add;{untyped};{Capture(()=>Add(empty,null!,untyped))}");
 }
 }
 static int Add(UIElementCollection c,UIElement child,bool untyped)=>untyped?((IList)c).Add(child):c.Add(child);
 static string Capture(Action action){try{action();return "ok";}catch(Exception e){return e.GetType().Name+":"+(e as ArgumentException)?.ParamName;}}
}

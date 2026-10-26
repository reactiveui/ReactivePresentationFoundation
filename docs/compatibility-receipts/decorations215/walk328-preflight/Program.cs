using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public sealed class Owner : FrameworkElement { public void Add(object child)=>AddLogicalChild(child); public void Raw(Visual child)=>AddVisualChild(child); }
public static class Program
{
 static readonly List<string> Trace=new(); static bool Active; static string? ThrowAt; static readonly Exception Original=new InvalidOperationException("original");
 public static readonly DependencyProperty AProperty=DependencyProperty.RegisterAttached("A",typeof(string),typeof(Program),new FrameworkPropertyMetadata("a0",FrameworkPropertyMetadataOptions.Inherits,Changed));
 public static readonly DependencyProperty BProperty=DependencyProperty.RegisterAttached("B",typeof(string),typeof(Program),new FrameworkPropertyMetadata("b0",FrameworkPropertyMetadataOptions.Inherits,Changed));
 static void Changed(DependencyObject sender,DependencyPropertyChangedEventArgs e){if(!Active)return;var key=((FrameworkElement)sender).Name+"."+e.Property.Name;Trace.Add(key+":"+e.OldValue+">"+e.NewValue);if(key==ThrowAt)throw Original;}
 static string Value(FrameworkElement e)=>e.GetValue(AProperty)+","+e.GetValue(BProperty);
 static void Walk(bool detach,string? point)
 {
 var owner=new StackPanel{Name="owner"};owner.SetValue(AProperty,"a1");owner.SetValue(BProperty,"b1");var root=new StackPanel{Name="root"};var child=new Button{Name="child"};root.Children.Add(child);if(detach)owner.Children.Add(root);_=Value(root);_=Value(child);Trace.Clear();ThrowAt=point;Active=true;Exception? error=null;try{if(detach)owner.Children.Remove(root);else owner.Children.Add(root);}catch(Exception e){error=e;}finally{Active=false;}
 Console.WriteLine($"walk;{detach};{point??"none"};{string.Join("|",Trace)};{ReferenceEquals(error,Original)};root={Value(root)};child={Value(child)};count={owner.Children.Count};logical={ReferenceEquals(root.Parent,owner)};visual={ReferenceEquals(VisualTreeHelper.GetParent(root),owner)}");
 }
 [STAThread]public static void Main()
 {
 foreach(var detach in new[]{false,true})foreach(var point in new string?[]{null,"root.A","child.A"})Walk(detach,point);
 var p=new Owner();var count=0;p.Initialized+=(_,_)=>count++;p.Measure(new Size(20,20));p.Arrange(new Rect(0,0,20,20));Console.WriteLine($"layout;{p.IsInitialized};{count}");
 var raw=new Owner();var c=new Border();raw.Raw(c);Console.WriteLine($"raw;{raw.IsInitialized};{c.IsInitialized}");
 var logical=new Owner();var lc=new Border();logical.Add(lc);Console.WriteLine($"logical;{logical.IsInitialized};{lc.IsInitialized}");
 var batched=new Owner();var bc=new Border();batched.BeginInit();bc.BeginInit();batched.Raw(bc);batched.EndInit();Console.WriteLine($"batch-root;{batched.IsInitialized};{bc.IsInitialized}");bc.EndInit();Console.WriteLine($"batch-child;{batched.IsInitialized};{bc.IsInitialized}");
 }
}

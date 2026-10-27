using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
public sealed class P:Panel {
 public int Calls;public List<string> Log=new();public IEnumerator LC=>LogicalChildren;
 protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent){Calls++;return base.CreateUIElementCollection(logicalParent);}
 protected override void OnIsItemsHostChanged(bool oldIsItemsHost,bool newIsItemsHost){int n=0;var e=LC;while(e.MoveNext())n++;Log.Add($"{oldIsItemsHost}>{newIsItemsHost}:{IsItemsHost}:{n}");base.OnIsItemsHostChanged(oldIsItemsHost,newIsItemsHost);}
}
public static class Program{
 static string Error(Action action){try{action();return "none";}catch(Exception e){return e.GetType().Name+":"+e.Message;}}
 [STAThread]public static void Main(){
 var type=typeof(Panel);var dp=Panel.IsItemsHostProperty;var md=(FrameworkPropertyMetadata)dp.GetMetadata(type);var prop=type.GetProperty("IsItemsHost")!;var hook=type.GetMethod("OnIsItemsHostChanged",BindingFlags.Instance|BindingFlags.NonPublic)!;var args=hook.GetParameters();
 Console.WriteLine($"metadata;{dp.Name};{dp.PropertyType.Name};{dp.OwnerType==type};{md.DefaultValue};{md.IsNotDataBindable};{md.AffectsMeasure};{md.Inherits};{md.PropertyChangedCallback!.Method.Name}");
 Console.WriteLine($"attributes;{type.GetCustomAttribute<LocalizabilityAttribute>()!.Category};{prop.GetCustomAttribute<BindableAttribute>()!.Bindable};{prop.GetCustomAttribute<CategoryAttribute>()!.Category}");
 Console.WriteLine($"hook;{hook.IsFamily};{hook.IsVirtual};{hook.IsFinal};{args[0].Name};{args[1].Name}");
 var p=new P();p.IsItemsHost=false;Console.WriteLine($"initial;{p.IsItemsHost};{p.Calls};{p.Log.Count};{p.LC.MoveNext()}");
 var c=p.Children;var first=new Border();c.Add(first);p.IsItemsHost=true;p.IsItemsHost=true;Console.WriteLine($"flag;{c.Count};{p.LC.MoveNext()};{ReferenceEquals(first.Parent,p)};{p.Calls};{string.Join(",",p.Log)}");
 Console.WriteLine("getter;"+Error(()=>{_=p.Children;}));Console.WriteLine("markup;"+Error(()=>((IAddChild)p).AddChild(new Border())));
 var second=new Border();Console.WriteLine("cached;"+Error(()=>c.Add(second)));Console.WriteLine($"held;{c.Count};{ReferenceEquals(second.Parent,p)};{ReferenceEquals(VisualTreeHelper.GetParent(second),p)}");
 p.IsItemsHost=false;Console.WriteLine($"off;{ReferenceEquals(c,p.Children)};{c.Count};{p.Calls};{string.Join(",",p.Log)}");
 var empty=new P{IsItemsHost=true};Console.WriteLine("empty-getter;"+Error(()=>{_=empty.Children;}));Console.WriteLine($"empty-lazy;{empty.Calls};{empty.LC.MoveNext()}");
 }
}

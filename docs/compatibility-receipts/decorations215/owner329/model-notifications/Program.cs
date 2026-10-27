using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
public sealed class Logical:FrameworkElement{public void Own(object c)=>AddLogicalChild(c);}
public static class Program{
 static string Error(Action a){try{a();return "none";}catch(Exception e){return e.GetType().Name+":"+(e is ArgumentException arg?arg.ParamName:"");}}
 [STAThread]public static void Main(){
 foreach(bool fail in new[]{false,true}){var o=new ItemsControl();var c=new Border();var log=new List<string>();c.Initialized+=(_,_)=>{log.Add($"init:{o.Items.Count}:{ReferenceEquals(c.Parent,o)}");if(fail)throw new InvalidOperationException("init");};((INotifyPropertyChanged)o.Items).PropertyChanged+=(_,e)=>log.Add($"prop:{e.PropertyName}:{o.Items.Count}:{ReferenceEquals(c.Parent,o)}");((INotifyCollectionChanged)o.Items).CollectionChanged+=(_,e)=>log.Add($"collection:{e.Action}:{o.Items.Count}:{ReferenceEquals(c.Parent,o)}");var error=Error(()=>o.Items.Add(c));Console.WriteLine($"add;{fail};{error};count={o.Items.Count};parent={ReferenceEquals(c.Parent,o)};{string.Join("|",log)}");Console.WriteLine($"dup;{fail};{Error(()=>o.Items.Add(c))};count={o.Items.Count};parent={ReferenceEquals(c.Parent,o)}");Console.WriteLine($"remove;{fail};{Error(()=>o.Items.Remove(c))};count={o.Items.Count};parent={ReferenceEquals(c.Parent,o)}");}
 var own=new Logical();var foreign=new Border();own.Own(foreign);var i=new ItemsControl();Console.WriteLine($"foreign;{Error(()=>i.Items.Add(foreign))};count={i.Items.Count};same={ReferenceEquals(foreign.Parent,own)}");
 var sourceChild=new Border();var sourced=new ItemsControl{ItemsSource=new object[]{sourceChild}};Console.WriteLine($"source;{sourceChild.Parent is null};count={sourced.Items.Count}");
 var x=new ItemsControl();var a=new Border();var b=new Border();x.Items.Add(a);Console.WriteLine($"set;{Error(()=>x.Items[0]=b)};a={a.Parent is null};b={ReferenceEquals(b.Parent,x)}");x.Items.Clear();Console.WriteLine($"clear;{b.Parent is null};count={x.Items.Count}");
 }
}

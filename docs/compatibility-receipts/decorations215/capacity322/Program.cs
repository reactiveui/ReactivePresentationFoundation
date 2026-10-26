using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
public static class Program
{
 [STAThread]public static void Main()
 {
 var type=typeof(UIElementCollection);var property=type.GetProperty("Capacity",BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly)!;
 Console.WriteLine($"shape;{property.PropertyType};{property.GetMethod!.IsVirtual};{property.SetMethod!.IsVirtual};{property.GetMethod.IsFinal};{property.SetMethod.IsFinal}");
 var panel=new StackPanel();Console.WriteLine("initial;"+panel.Children.Capacity);
 for(int i=0;i<8;i++){panel.Children.Add(new Border());Console.WriteLine($"grow;{i+1};{panel.Children.Capacity}");}
 panel.Children.Clear();Console.WriteLine($"clear;{panel.Children.Count};{panel.Children.Capacity}");panel.Children.Capacity=0;Console.WriteLine("reset;"+panel.Children.Capacity);
 panel.Children.Capacity=5;for(int i=0;i<6;i++)panel.Children.Add(new Border());Console.WriteLine($"reserve-grow;{panel.Children.Count};{panel.Children.Capacity}");
 foreach(int size in new[]{-1,0,5,6,12})Console.WriteLine($"set;{size};{Capture(()=>panel.Children.Capacity=size)};{panel.Children.Capacity};{panel.Children.Count}");
 var enumerator=((IEnumerable)panel.Children).GetEnumerator();panel.Children.Capacity=20;Console.WriteLine($"enumeration;{Capture(()=>enumerator.MoveNext())};{enumerator.Current is Border}");
 string? read=null,write=null;var thread=new Thread(()=>{read=Capture(()=>Console.WriteLine("foreign-read-value;"+panel.Children.Capacity));write=Capture(()=>panel.Children.Capacity=-1);});thread.Start();if(!thread.Join(TimeSpan.FromSeconds(10)))throw new TimeoutException();Console.WriteLine($"foreign;{read};{write}");
 var owner=new StackPanel();var child=new Border();owner.Children.Add(child);Console.WriteLine($"ownership;{child.Parent==owner};{owner.Children.Count}");
 }
 static string Capture(Action action){try{action();return "ok";}catch(Exception e){return e.GetType().Name+":"+(e as ArgumentException)?.ParamName;}}
}

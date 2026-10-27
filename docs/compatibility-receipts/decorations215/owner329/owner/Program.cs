using System;
using System.Threading;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
public static class Program {
 static string Foreign(Action action){string result="none";var t=new Thread(()=>{try{action();}catch(Exception e){result=e.GetType().Name;}});t.Start();t.Join();return result;}
 [STAThread]public static void Main(){
 var method=typeof(ItemsControl).GetMethod("GetItemsOwner")!;Console.WriteLine($"api;{method.IsPublic};{method.IsStatic};{method.ReturnType==typeof(ItemsControl)};{method.GetParameters()[0].ParameterType==typeof(DependencyObject)};{method.GetParameters()[0].Name}");
 Console.WriteLine($"null;{ItemsControl.GetItemsOwner(null!) is null};nonpanel;{ItemsControl.GetItemsOwner(new Border()) is null}");
 var plain=new StackPanel();Console.WriteLine($"plain;{ItemsControl.GetItemsOwner(plain) is null}");plain.IsItemsHost=true;Console.WriteLine($"standalone;{ItemsControl.GetItemsOwner(plain) is null}");
 var logical=new ItemsControl();logical.Items.Add(plain);Console.WriteLine($"logical;{ReferenceEquals(plain.Parent,logical)};{ItemsControl.GetItemsOwner(plain) is null}");
 foreach(bool nested in new[]{false,true}){var owner=new ItemsControl();var host=new FrameworkElementFactory(typeof(StackPanel)){Name="Host"};host.SetValue(Panel.IsItemsHostProperty,true);FrameworkElementFactory root=host;if(nested){root=new FrameworkElementFactory(typeof(Border));root.AppendChild(host);}var template=new ControlTemplate(typeof(ItemsControl)){VisualTree=root};owner.Template=template;var applied=owner.ApplyTemplate();var p=(Panel)template.FindName("Host",owner);Console.WriteLine($"template;{nested};{applied};{ReferenceEquals(p.TemplatedParent,owner)};{ReferenceEquals(ItemsControl.GetItemsOwner(p),owner)}");p.IsItemsHost=false;Console.WriteLine($"off;{nested};{ItemsControl.GetItemsOwner(p) is null}");p.IsItemsHost=true;Console.WriteLine($"on;{nested};{ReferenceEquals(ItemsControl.GetItemsOwner(p),owner)}");}
 Console.WriteLine($"foreign;{Foreign(()=>ItemsControl.GetItemsOwner(null!))};{Foreign(()=>ItemsControl.GetItemsOwner(new DependencyObject()))};{Foreign(()=>ItemsControl.GetItemsOwner(plain))}");
 }
}

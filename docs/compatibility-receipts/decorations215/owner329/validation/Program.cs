using System;
using System.Windows;
using System.Windows.Controls;
public sealed class C:ComboBox{public void Prepare(ComboBoxItem item)=>PrepareContainerForItemOverride(item,item);}
public static class Program{
 static string Error(Action a){try{a();return "none";}catch(Exception e){return e.GetType().Name+":"+e.Message.Split('\n')[0];}}
 [STAThread]public static void Main(){
 var o=new ItemsControl();var b=new Border();o.Items.Add(b);Console.WriteLine($"dup;{Error(()=>o.Items.Add(b))};{o.Items.Count};{ReferenceEquals(b.Parent,o)}");
 var p=new StackPanel();var c=new Border();p.Children.Add(c);Console.WriteLine($"foreign;{Error(()=>o.Items.Add(c))};{o.Items.Count};{ReferenceEquals(c.Parent,p)}");
 var menu=new MenuItem();Console.WriteLine($"self;{Error(()=>menu.Items.Add(menu))};{menu.Items.Count};{menu.Parent is null};{Error(()=>menu.Measure(new Size(100,100)))}");
 var first=new TabControl();var second=new TabControl();var tab=new TabItem{Header="header",Content=new Border()};first.Items.Add(tab);Console.WriteLine($"tab;{Error(()=>second.Items.Add(tab))};{second.Items.Count};{Error(()=>second.Measure(new Size(100,100)))};{ReferenceEquals(tab.Parent,first)}");
 var cbitem=new ComboBoxItem{IsSelected=true};var original=new ComboBox();original.Items.Add(cbitem);var other=new C();Console.WriteLine($"combo;{Error(()=>other.Items.Add(cbitem))};{other.Items.Count};prepare={Error(()=>other.Prepare(cbitem))};{ReferenceEquals(cbitem.Parent,original)}");
 var sm=ItemsControl.ItemsSourceProperty.GetMetadata(typeof(ItemsControl));Console.WriteLine($"source-metadata;coerce={sm.CoerceValueCallback?.Method.Name};changed={sm.PropertyChangedCallback?.Method.Name}");var source=new object[]{1};var local=new ItemsControl();local.Items.Add(new object());Console.WriteLine($"source;{Error(()=>local.ItemsSource=source)};{local.Items.Count};{ReferenceEquals(local.ItemsSource,source)}");
 var retry=new ItemsControl();retry.Items.Add(new object());var rs=new object[]{new object()};_=Error(()=>retry.ItemsSource=rs);Console.WriteLine($"retry-rejected;{retry.ItemsSource is null};raw={ReferenceEquals(retry.GetValue(ItemsControl.ItemsSourceProperty),rs)};{retry.Items.Count}");retry.Items.Clear();var re=Error(()=>retry.ItemsSource=rs);Console.WriteLine($"retry-same;{re};{retry.ItemsSource is null};{retry.Items.Count}");retry.ItemsSource=null;retry.ItemsSource=rs;Console.WriteLine($"retry-reset;{ReferenceEquals(retry.ItemsSource,rs)};{retry.Items.Count}");
var same=new ItemsControl();var a=new Border();same.Items.Add(a);Console.WriteLine($"same;{Error(()=>same.Items[0]=a)};{same.Items.Count};{ReferenceEquals(a.Parent,same)}");var fresh=new Border();fresh.Initialized+=(_,_)=>throw new InvalidOperationException("new init");Console.WriteLine($"replace-throw;{Error(()=>same.Items[0]=fresh)};old={ReferenceEquals(same.Items[0],a)};oldParent={ReferenceEquals(a.Parent,same)};newParent={ReferenceEquals(fresh.Parent,same)}");
 }
}

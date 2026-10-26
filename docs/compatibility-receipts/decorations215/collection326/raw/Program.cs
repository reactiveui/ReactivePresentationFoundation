using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public static class Program
{
 [STAThread]public static void Main()
 {
 foreach(bool remove in new[]{false,true}){var owner=new AuthorityDecorator();var child=new LateChild();owner.PreOwn(child);var descendant=new FrameworkElement();child.After=()=>{if(remove)owner.Release(child);child.Raw(descendant);};owner.Child=child;Console.WriteLine($"preowned;{remove};{owner.IsInitialized};{child.IsInitialized};{descendant.IsInitialized};{child.Parent is null};{VisualTreeHelper.GetParent(descendant)==child}");}
 foreach(var visibility in new[]{Visibility.Collapsed,Visibility.Visible}){var owner=new Root(new List<string>()){Visibility=visibility};owner.BeginInit();owner.EndInit();owner.Measure(new Size(17,17));bool valid=owner.IsMeasureValid;var child=new FrameworkElement();int calls=0;child.Initialized+=(_,_)=>calls++;owner.Raw(child);Console.WriteLine($"dirty;{visibility};{valid};{owner.IsMeasureValid};{child.IsInitialized};{calls}");}
 var order=new List<string>();var root=new Root(order);var a=new FrameworkElement();var b=new FrameworkElement();root.Raw(a);root.Raw(b);a.Initialized+=(_,_)=>order.Add("first");b.Initialized+=(_,_)=>order.Add("second");root.Initialized+=(_,_)=>order.Add("root");root.BeginInit();root.EndInit();root.Measure(new Size(19,19));root.Arrange(new Rect(0,0,19,19));Console.WriteLine("late-order;"+string.Join(",",order));
 var errors=new List<string>();var earlyRoot=new Root(errors);var first=new FrameworkElement();var second=new FrameworkElement();var original=new Exception("first");first.Initialized+=(_,_)=>{errors.Add("first");throw original;};second.Initialized+=(_,_)=>{errors.Add("second");throw new Exception("second");};Exception? firstError=null;Exception? secondError=null;try{earlyRoot.Raw(first);}catch(Exception e){firstError=e;}try{earlyRoot.Raw(second);}catch(Exception e){secondError=e;}earlyRoot.Initialized+=(_,_)=>errors.Add("root");earlyRoot.BeginInit();earlyRoot.EndInit();earlyRoot.Measure(new Size(19,19));Console.WriteLine($"early-errors;{ReferenceEquals(firstError,original)};{secondError?.Message};{first.IsInitialized};{second.IsInitialized};{string.Join(",",errors)}");
 var windowOrder=new List<string>();var window=new Window();var content=new Border();window.Initialized+=(_,_)=>windowOrder.Add("window initialized");content.Initialized+=(_,_)=>windowOrder.Add("child initialized");window.Content=content;Console.WriteLine("content-init-order;"+string.Join(",",windowOrder));window.Close();
 var panel=new StackPanel();bool seen=false;var pchild=new Border();pchild.Initialized+=(_,_)=>seen=panel.IsInitialized;panel.Children.Add(pchild);Console.WriteLine($"logical-owner-init;{seen};{panel.IsInitialized}");
 }
}
public class AuthorityDecorator:Decorator{FrameworkElement? logical;protected override IEnumerator LogicalChildren=>logical is null?Array.Empty<object>().GetEnumerator():new object[]{logical}.GetEnumerator();public void PreOwn(FrameworkElement child){logical=child;AddLogicalChild(child);}public void Release(FrameworkElement child){logical=null;RemoveLogicalChild(child);}}
public class LateChild:FrameworkElement{public Action? After;public void Raw(Visual child)=>AddVisualChild(child);protected override void OnVisualParentChanged(DependencyObject oldParent){base.OnVisualParentChanged(oldParent);var action=After;After=null;action?.Invoke();}}
public class Root:FrameworkElement{readonly List<string> order;readonly List<Visual> children=new();public Root(List<string> value){order=value;}public void Raw(Visual child){children.Add(child);AddVisualChild(child);}protected override int VisualChildrenCount=>children.Count;protected override Visual GetVisualChild(int index)=>children[index];protected override Size MeasureOverride(Size value){order.Add("measure");return new Size(17,17);}protected override Size ArrangeOverride(Size value){order.Add("arrange");return value;}}

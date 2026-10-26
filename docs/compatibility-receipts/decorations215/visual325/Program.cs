using System;
using System.Windows;
using System.Windows.Media;
public static class Program
{
 [STAThread]public static void Main()
 {
 foreach(var mode in new[]{0,1,2,3,4,5,6})
 {
 var owner=new ContainerVisual();var first=new Child();var second=new Child();var replacement=new ContainerVisual();owner.Children.Add(first);owner.Children.Add(second);bool secondCalled=false;var iterator=owner.Children.GetEnumerator();
 first.Changed=old=>{if(old is null)return;Console.WriteLine($"first;{mode};{owner.Children.Count};{owner.Children[0] is null};{second.Parent==owner}");string iteration="ok";try{iteration=iterator.MoveNext()+":"+(iterator.Current is null);}catch(Exception e){iteration=e.GetType().Name;}Console.WriteLine($"iterator-first;{mode};{iteration}");if(mode==1||mode==5)owner.Children.Add(replacement);if(mode==2||mode==3)throw new InvalidOperationException("native failure");};
 second.Changed=old=>{if(old is null)return;secondCalled=true;Console.WriteLine($"second;{mode};{owner.Children.Count};{owner.Children[0] is null};{owner.Children[1] is null}");if(mode==6)throw new InvalidOperationException("second failure");};
 string error="ok";try{if(mode==2||mode>=4)owner.Children.RemoveRange(0,2);else owner.Children.Clear();}catch(Exception e){error=e.GetType().Name+":"+e.Message;}
 Console.WriteLine($"after;{mode};{error};{owner.Children.Count};{first.Parent is null};{second.Parent is null};{replacement.Parent==owner};{secondCalled};{VisualTreeHelper.GetChildrenCount(owner)}");string afterIteration="ok";try{afterIteration=iterator.MoveNext().ToString();}catch(Exception e){afterIteration=e.GetType().Name;}Console.WriteLine($"iterator-after;{mode};{afterIteration}");
 }
 }
}
public class Child:ContainerVisual{public Action<DependencyObject?>? Changed;protected override void OnVisualParentChanged(DependencyObject oldParent){base.OnVisualParentChanged(oldParent);Changed?.Invoke(oldParent);}}

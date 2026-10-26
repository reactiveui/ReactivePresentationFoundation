using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
public static class Program
{
 [STAThread]public static void Main()
 {
 foreach(bool panel in new[]{false,true})
 {
 var c=panel?new StackPanel().Children:new UIElementCollection(new UIElement(),null);var child=new Border();c.Add(child);var visuals=(VisualCollection)c.SyncRoot;string[] results=new string[7];var thread=new Thread(()=>{Action[] actions={ ()=>_ = c[0],()=>_ = visuals[0],()=>c[0]=child,()=>c.Add(null!),()=>c.Insert(-1,null!),()=>c.Capacity=-1,()=>c.RemoveRange(-1,0)};for(int i=0;i<actions.Length;i++)try{actions[i]();results[i]="ok";}catch(Exception e){results[i]=e.GetType().Name+":"+(e as ArgumentException)?.ParamName;}});thread.Start();if(!thread.Join(TimeSpan.FromSeconds(10)))throw new TimeoutException();Console.WriteLine($"foreign-owner;{panel};{string.Join(";",results)}");
 }
 }
}

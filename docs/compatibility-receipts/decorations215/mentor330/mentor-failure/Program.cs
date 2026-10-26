using System;using System.Collections.Generic;using System.Windows;using System.Windows.Media;
class Program {
 [STAThread] static void Main(){foreach(var cache in new[]{false,true}){
 var events=new List<string>();var child=new FrameworkElement();object brush=cache?new BitmapCacheBrush(child):new VisualBrush(child);var root=new FrameworkElement{DataContext="old",Tag=brush};
 root.DataContextChanged+=(_,_)=>{events.Add("owner");throw new InvalidOperationException("owner");};child.DataContextChanged+=(_,_)=>events.Add("child");
 try{root.DataContext="new";}catch(Exception e){events.Add("throw:"+e.Message);}
 var ownerValue=root.DataContext;var childValue=child.DataContext;Console.WriteLine($"{cache}: events={string.Join(",",events)} owner={root.DataContext} child={child.DataContext}");GC.KeepAlive(root);
 }}
}

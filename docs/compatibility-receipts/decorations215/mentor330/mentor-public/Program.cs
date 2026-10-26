using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
class Program
{
    [STAThread] static void Main()
    {
        foreach(var cache in new[]{false,true})
        {
            var leaf=new TextBlock();var child=new Border{Child=leaf};
            DependencyObject brush=cache?new BitmapCacheBrush():new VisualBrush();
            var property=cache?BitmapCacheBrush.TargetProperty:VisualBrush.VisualProperty;
            var root=new ContentControl{DataContext="initial",FontSize=19,Tag=brush};

            brush.SetValue(property,child);
            Console.WriteLine($"attach-{cache}: {child.DataContext}/{leaf.DataContext}/{leaf.FontSize} parent={child.Parent==null}/{VisualTreeHelper.GetParent(child)==null}");
            var events=new List<string>();root.DataContextChanged+=(_,_)=>events.Add("owner");child.DataContextChanged+=(_,_)=>events.Add("visual");
            root.DataContext="next";root.FontSize=27;
            Console.WriteLine($"update-{cache}: {child.DataContext}/{leaf.DataContext}/{leaf.FontSize} events={string.Join(",",events)}");
            root.Resources["width"]=13d;child.SetResourceReference(FrameworkElement.WidthProperty,"width");var before=child.Width;root.Resources["width"]=23d;
            Console.WriteLine($"resource-{cache}: {before}/{child.Width}");
            root.Tag=null;Console.WriteLine($"detach-{cache}: {child.DataContext??"null"}/{leaf.DataContext??"null"}");
            root.Tag=brush;var second=new FrameworkElement{Tag=brush};Console.WriteLine($"shared-{cache}: {child.DataContext??"null"}");second.Tag=null;Console.WriteLine($"sticky-{cache}: {child.DataContext??"null"}");
            GC.KeepAlive(second);GC.KeepAlive(root);
        }
    }
}

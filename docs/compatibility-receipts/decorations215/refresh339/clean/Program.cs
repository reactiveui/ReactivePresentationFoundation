using System;using System.Collections.Specialized;using System.Windows.Controls;
static class Program
{
 [STAThread]static void Main(){var c=new ItemsControl();c.Items.Add("initial");c.Items.Filter=_=>true;var nested=false;var refreshed=false;((INotifyCollectionChanged)c.Items).CollectionChanged+=(_,e)=>{Console.WriteLine($"first:{e.Action};has={c.HasItems};count={c.Items.Count}");if(e.Action==NotifyCollectionChangedAction.Add&&!nested){nested=true;c.Items.Clear();}};((INotifyCollectionChanged)c.Items).CollectionChanged+=(_,e)=>{Console.WriteLine($"second:{e.Action};has={c.HasItems};count={c.Items.Count}");if(e.Action==NotifyCollectionChangedAction.Add&&!refreshed){refreshed=true;c.Items.Refresh();}};c.Items.Add("outer");Console.WriteLine($"final;has={c.HasItems};count={c.Items.Count}");}
}

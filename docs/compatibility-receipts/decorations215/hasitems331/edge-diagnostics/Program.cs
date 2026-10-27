using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
public class C:ItemsControl {
 public bool Fail;public bool Reenter;public int Calls;
 protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){base.OnPropertyChanged(e);if(e.Property==HasItemsProperty){Console.WriteLine($"presence;{e.NewValue};count={Items.Count}");if(Reenter){Reenter=false;Items.Clear();}if(Fail)throw new InvalidOperationException("presence");}}
 protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e){Calls++;Console.WriteLine($"items;{e.Action};has={HasItems};count={Items.Count}");base.OnItemsChanged(e);}
}
public static class Program{
 static string E(Action a){try{a();return "none";}catch(Exception e){return e.GetType().Name+":"+e.Message.Split('\n')[0];}}
 [STAThread]public static void Main(){var a=new C{Fail=true};Console.WriteLine($"throw;{E(()=>a.Items.Add("a"))};has={a.HasItems};count={a.Items.Count};calls={a.Calls}");a.Fail=false;Console.WriteLine($"recover;{E(()=>a.Items.Clear())};has={a.HasItems};count={a.Items.Count};calls={a.Calls}");var b=new C{Reenter=true};Console.WriteLine($"reenter;{E(()=>b.Items.Add("a"))};has={b.HasItems};count={b.Items.Count};calls={b.Calls}");
 var c=new C();c.Items.Filter=_=>false;c.Items.Add("hidden");Console.WriteLine($"local-add;has={c.HasItems};count={c.Items.Count};empty={c.Items.IsEmpty}");c.Items.Refresh();Console.WriteLine($"local-refresh;has={c.HasItems};count={c.Items.Count};empty={c.Items.IsEmpty}");
 }
}

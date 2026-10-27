using System; using System.Collections.ObjectModel; using System.Collections.Specialized; using System.ComponentModel; using System.Windows.Controls; using System.Windows.Data;
static class Program
{
 [STAThread] static void Main()
 {
  var status=new StatusProbe(new[]{"status"}); Console.WriteLine($"status-initial;needs={status.NeedsRefresh}"); status.Refresh(); Console.WriteLine($"status-refreshed;needs={status.NeedsRefresh}"); status.Extra=true; Console.WriteLine($"status-extra;needs={status.NeedsRefresh}");
  var pendingSource=new ObservableCollection<string>{"pending"}; var pendingView=new ListCollectionView(pendingSource); pendingSource.Add("added"); Console.WriteLine($"pending-add;needs={pendingView.NeedsRefresh}"); Observe("pending",pendingView); using(pendingView.DeferRefresh()){} Console.WriteLine($"pending-after-defer;needs={pendingView.NeedsRefresh}");
  var source=new ObservableCollection<string>{"a","b"}; var direct=new ListCollectionView(source); Observe("direct",direct); direct.Refresh(); source.Add("c"); direct.MoveCurrentToLast(); direct.Refresh();
  var owner=new ItemsControl(); Observe("owner",owner.Items); owner.ItemsSource=new[]{"a","b"}; owner.Items.Refresh(); owner.ItemsSource=null;
  var explicitOwner=new ItemsControl(); Observe("explicit-owner",explicitOwner.Items); var explicitView=new ListCollectionView(new[]{"c","d"}); Observe("explicit-view",explicitView); explicitOwner.ItemsSource=explicitView; explicitOwner.Items.Refresh();
  var cachedSource=new[]{"e","f"}; var cached=CollectionViewSource.GetDefaultView(cachedSource); cached.Refresh(); var cachedOwner=new ItemsControl(); Observe("cached-owner",cachedOwner.Items); Observe("cached-view",cached); cachedOwner.ItemsSource=cachedSource;
 }
 static void Observe(string name,ICollectionView view)
 {
  view.CurrentChanging+=(_,e)=>Console.WriteLine($"{name};changing;cancelable={e.IsCancelable};pos={view.CurrentPosition};item={view.CurrentItem}");
  view.CurrentChanged+=(_,_)=>Console.WriteLine($"{name};changed;pos={view.CurrentPosition};item={view.CurrentItem}");
  view.CollectionChanged+=(_,e)=>Console.WriteLine($"{name};collection={e.Action};pos={view.CurrentPosition};item={view.CurrentItem}");
 }
 sealed class StatusProbe(System.Collections.IEnumerable source):CollectionView(source){ public bool Extra; public override bool NeedsRefresh=>Extra||base.NeedsRefresh; }
}

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
sealed class Item : INotifyPropertyChanged {
 public required string Id {get;init;} public object Group {get;set;}="A"; public int Secondary {get;set;} int key; public int Key {get=>key;set{key=value;PropertyChanged?.Invoke(this,new(nameof(Key)));}} public event PropertyChangedEventHandler? PropertyChanged; public override string ToString()=>Id+":"+Key;
}
class Program {
 static ListCollectionView v=null!; static int n; static string Arr(IEnumerable a)=>"["+string.Join(",",a.Cast<object>().Select(x=>x is CollectionViewGroup g?g.Name+":"+Arr(g.Items):x.ToString()))+"]";
 static void Log(string e)=>Console.WriteLine($"{++n:D2} {e} | count={v.Count};pos={v.CurrentPosition};cur={v.CurrentItem};flat={Arr(v)};tree={Arr(v.Groups!)}");
 static void Pump(){var f=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>f.Continue=false));Dispatcher.PushFrame(f);}
 static void Run(string name) {
 Console.WriteLine("CASE "+name);n=0;
 var a=new Item{Id="a",Key=1,Group="A",Secondary=2};var b=new Item{Id="b",Key=2,Group="A",Secondary=1};var c=new Item{Id="c",Key=3,Group="B",Secondary=0};var d=new Item{Id="d",Key=4,Group="B"};
 if(name=="cross-leaf")b.Group="B";
 if(name=="multi") {a.Group=new[]{"A","B"};b.Group=new[]{"A","B"};}
 var src=new ObservableCollection<Item>{a,b,c,d};if(name=="duplicate")src.Insert(1,a);
 v=new ListCollectionView(src);v.SortDescriptions.Add(new(nameof(Item.Key),ListSortDirection.Ascending));if(name=="two-sort")v.SortDescriptions.Add(new(nameof(Item.Secondary),ListSortDirection.Ascending));v.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Group)));var live=(ICollectionViewLiveShaping)v;live.IsLiveSorting=true;
 if(name=="filter") {v.Filter=o=>((Item)o).Key<4;live.IsLiveFiltering=false;}
 v.MoveCurrentTo(name=="current-other"?b:a);
 foreach(CollectionViewGroup g in v.Groups!) ((INotifyCollectionChanged)g.Items).CollectionChanged+=(s,e)=>Log($"group({g.Name}) {e.Action} {e.OldStartingIndex}->{e.NewStartingIndex}");
 ((INotifyCollectionChanged)v).CollectionChanged+=(s,e)=>Log($"view {e.Action} {e.OldStartingIndex}->{e.NewStartingIndex}");v.CurrentChanging+=(s,e)=>Log("CurrentChanging cancelable="+e.IsCancelable);v.CurrentChanged+=(s,e)=>Log("CurrentChanged");((INotifyPropertyChanged)v).PropertyChanged+=(s,e)=>Log("Property "+e.PropertyName);
 Log("before");if(name=="retained")a.Group="B";a.Key=name=="two-sort"?2:5;Log("immediate");Pump();Log("pumped");
 }
 [STAThread]static void Main(){foreach(var x in new[]{"same-leaf","cross-leaf","current-other","duplicate","multi","retained","two-sort","filter"})Run(x);}
}

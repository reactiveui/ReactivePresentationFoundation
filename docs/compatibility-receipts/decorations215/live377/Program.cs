using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
class Program {
[STAThread] static void Main() {
 var sa=new SortRow("a",0); var sb=new SortRow("b",1); var sc=new SortRow("c",2); var sd=new SortRow("d",3);
 var sv=new ListCollectionView(new ObservableCollection<SortRow>{sa,sb,sc,sd}); sv.SortDescriptions.Add(new SortDescription(nameof(SortRow.Key),ListSortDirection.Ascending)); sv.IsLiveSorting=true;
 var fired=false; ((INotifyCollectionChanged)sv).CollectionChanged+=(s,e)=> {Console.WriteLine("sort event "+e.Action+" "+e.OldStartingIndex+">"+e.NewStartingIndex+" "+string.Join(",",sv.Cast<SortRow>().Select(x=>x.Name+":"+x.Key))); if(!fired){fired=true;sb.Key=21;}};
 sa.Key=10;sb.Key=11;sc.Key=12;
 var sf=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>sf.Continue=false)); Dispatcher.PushFrame(sf);
 Console.WriteLine("sort final "+string.Join(",",sv.Cast<SortRow>().Select(x=>x.Name+":"+x.Key)));
 foreach (var mode in new[]{"group", "filter"}) {
  var a=new Row("a","A",true); var b=new Row("b","B", mode!="filter");
  var view=new ListCollectionView(new ObservableCollection<Row>{a,b});
  view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
  view.LiveGroupingProperties.Add(nameof(Row.Group)); view.IsLiveGrouping=true;
  if(mode=="filter") { view.Filter=x=>((Row)x).Included; view.LiveFilteringProperties.Add(nameof(Row.Included)); view.IsLiveFiltering=true; }
  view.NewItemPlaceholderPosition=NewItemPlaceholderPosition.AtBeginning;
  view.AddNewItem(new Row("n","N",true));
  Console.WriteLine(mode+" before "+Snapshot(view));
  ((INotifyCollectionChanged)view).CollectionChanged+=(s,e)=>Console.WriteLine(mode+" event "+e.Action+" "+e.OldStartingIndex+">"+e.NewStartingIndex+" "+Snapshot(view));
  if(mode=="group") b.Group="A"; else b.Included=true;
  var frame=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false)); Dispatcher.PushFrame(frame);
  Console.WriteLine(mode+" after "+Snapshot(view));
 }
}
static string Snapshot(ListCollectionView v)=>string.Join(",",v.Cast<object>().Select(x=>ReferenceEquals(x,CollectionView.NewItemPlaceholder)?"PH":((Row)x).Name))+" current="+((v.CurrentItem as Row)?.Name??"null")+"@"+v.CurrentPosition;
class SortRow(string name,int key):INotifyPropertyChanged {public string Name {get;}=name;int k=key;public int Key {get=>k;set {k=value;PropertyChanged?.Invoke(this,new(nameof(Key)));}} public event PropertyChangedEventHandler? PropertyChanged;}
class Row(string name,string group,bool included):INotifyPropertyChanged {
 public string Name {get;}=name; string g=group; bool i=included;
 public string Group {get=>g;set {g=value;PropertyChanged?.Invoke(this,new(nameof(Group)));}}
 public bool Included {get=>i;set {i=value;PropertyChanged?.Invoke(this,new(nameof(Included)));}}
 public event PropertyChangedEventHandler? PropertyChanged;
}
}

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
class Row(string id, int key) : INotifyPropertyChanged {
 public string Id { get; } = id; public int Key { get; private set; } = key;
 public event PropertyChangedEventHandler? PropertyChanged;
 public void Set(int k) { Key=k; PropertyChanged?.Invoke(this, new(nameof(Key))); }
}
class Program {
 static string Names(IEnumerable list) => string.Join(",",list.Cast<Row>().Select(r=>r.Id));
 static void Pump() { var f=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>f.Continue=false)); Dispatcher.PushFrame(f); }
 static void Run(int count,int dirtyCount,bool reverse,bool ties) {
  var rows=Enumerable.Range(0,count).Select(i=>new Row($"r{i:D3}",i)).ToList();
  var v=new ListCollectionView(new ObservableCollection<Row>(rows)); v.SortDescriptions.Add(new(nameof(Row.Key),ListSortDirection.Ascending)); ((ICollectionViewLiveShaping)v).IsLiveSorting=true;
  var ev=new List<string>(); ((INotifyCollectionChanged)v).CollectionChanged+=(_,e)=>ev.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}:{Names(e.OldItems??Array.Empty<Row>())}");
  var dirty=rows.Take(dirtyCount); if(reverse) dirty=dirty.Reverse();
  foreach(var row in dirty) { var i=int.Parse(row.Id.AsSpan(1)); row.Set(ties ? 1000 : 1000 + (dirtyCount - 1 - i)); }
  var immediate=Names(v); var instant=ev.Count; Pump();
  Console.WriteLine($"case count={count} dirty={dirtyCount} reverse={reverse} ties={ties} ratio={dirtyCount/(count+1.0):F6}\nimmediate={immediate}\nimmediateEvents={instant}\nafter={Names(v)}\nevents={string.Join("|",ev)}");
 }
 [STAThread] static void Main() {
  Console.WriteLine(System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
  foreach(var (count,dirty) in new[]{(100,79),(100,80),(100,81),(99,80)}) foreach(bool ties in new[]{true,false}) foreach(bool reverse in new[]{false,true}) Run(count,dirty,reverse,ties);
 }
}

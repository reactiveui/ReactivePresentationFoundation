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
 static void Run(string label, List<Row> src, Action<List<Row>> mutate) {
  var v=new ListCollectionView(new ObservableCollection<Row>(src)); v.SortDescriptions.Add(new(nameof(Row.Key),ListSortDirection.Ascending)); ((ICollectionViewLiveShaping)v).IsLiveSorting=true;
  var ev=new List<string>(); ((INotifyCollectionChanged)v).CollectionChanged+=(_,e)=>ev.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}:{Names(e.OldItems??Array.Empty<Row>())}");
  var before=Names(v); mutate(src); var immediate=Names(v); var instant=ev.Count; Pump();
  Console.WriteLine($"{label}\nbefore={before}\nimmediate={immediate}\nimmediateEvents={instant}\nafter={Names(v)}\nevents={string.Join("|",ev)}");
 }
 static void Equal(string label,int n,int dirtyCount,bool reverse,bool duplicate) {
  var rows=Enumerable.Range(0,n).Select(i=>new Row($"e{i:D3}",3)).ToList();
  var dirty=Enumerable.Range(0,dirtyCount).Select(i=>new Row($"x{i:D2}",1)).ToList();
  var src=dirty.Concat(new[]{new Row("mid",2)}).Concat(rows).ToList(); if(duplicate) src.Insert(2,dirty[0]);
  Run(label,src,_=>{ foreach(var row in reverse?dirty.AsEnumerable().Reverse():dirty) row.Set(3); });
 }
 static void Dense(string label,int n,int dirtyCount,bool reverse) {
  var rows=Enumerable.Range(0,n).Select(i=>new Row($"r{i:D3}",i)).ToList();
  Run(label,rows,_=>{ foreach(var row in reverse?rows.Take(dirtyCount).Reverse():rows.Take(dirtyCount)) row.Set(1000); });
 }
 [STAThread] static void Main() {
  Console.WriteLine(System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
  Equal("single-equal-100",100,1,false,false); Equal("multi-equal-100-forward",100,3,false,false); Equal("multi-equal-100-reverse",100,3,true,false); Equal("duplicate-equal-100",100,2,false,true);
  Equal("single-equal-350",350,1,false,false); Dense("dense-80pct-forward",100,80,false); Dense("dense-80pct-reverse",100,80,true); Dense("sparse-79pct",100,79,false);
 }
}

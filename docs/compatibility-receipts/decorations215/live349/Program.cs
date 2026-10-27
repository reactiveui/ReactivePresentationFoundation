using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
class Row(string id, int key) : INotifyPropertyChanged {
 public string Id { get; } = id; public int Key { get; set; } = key;
 public event PropertyChangedEventHandler? PropertyChanged;
 public void Notify(string? name = nameof(Key)) => PropertyChanged?.Invoke(this, new(name));
}
class Program {
 static string Names(IEnumerable list) => string.Join(",", list.Cast<Row>().Select(r => $"{r.Id}({r.Key})"));
 static void Pump() { var f = new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => f.Continue = false)); Dispatcher.PushFrame(f); }
 static string Describe(NotifyCollectionChangedEventArgs e) => $"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex} old={Names(e.OldItems ?? Array.Empty<Row>())} new={Names(e.NewItems ?? Array.Empty<Row>())}";
 static void Run(ListSortDirection direction, int initial, int copies, string? property) {
  var x = new Row("x", initial); var a = new Row("a", 3); var b = new Row("b", 3); var c = new Row("c", 3); var m = new Row("m",initial == 1 ? 2 : 4);
  var src = new ObservableCollection<Row>{x,a}; if(copies == 2) src.Add(x); src.Add(m); src.Add(b); src.Add(c);
  var v = new ListCollectionView(src); v.SortDescriptions.Add(new(nameof(Row.Key), direction)); ((ICollectionViewLiveShaping)v).IsLiveSorting = true;
  var ev = new List<string>(); ((INotifyCollectionChanged)v).CollectionChanged += (_,e) => ev.Add(Describe(e) + " view=" + Names(v));
  var before = Names(v); x.Key = 3; x.Notify(property); var immediate = Names(v); var immediateEvents = string.Join("|", ev);
  Pump(); Console.WriteLine($"{direction}/initial={initial}/copies={copies}/property={property ?? "<null>"}: before={before}; immediate={immediate}; immediateEvents=[{immediateEvents}]; pumped={Names(v)}; events=[{string.Join("|",ev)}]");
 }
 [STAThread] static void Main() { foreach(var d in new[]{ListSortDirection.Ascending,ListSortDirection.Descending}) foreach(var initial in new[]{1,5}) foreach(var copies in new[]{1,2}) foreach(var p in new string?[]{nameof(Row.Key),null,""}) Run(d,initial,copies,p); }
}

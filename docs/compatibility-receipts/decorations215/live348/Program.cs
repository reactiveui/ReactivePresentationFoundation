using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

class Row(string id, int key) : INotifyPropertyChanged {
 public string Id {get;} = id;
 public int Key {get; set;} = key;
 public event PropertyChangedEventHandler? PropertyChanged;
 public void Notify(string? name = nameof(Key)) => PropertyChanged?.Invoke(this, new(name));
}
class Program {
 static string Names(IEnumerable list) => string.Join(",", list.Cast<Row>().Select(r => r.Id));
 static string Groups(ListCollectionView v) => string.Join(";", v.Groups!.Cast<CollectionViewGroup>().Select(g => $"{g.Name}:{Names(g.Items)}"));
 static void Pump() { var f = new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => f.Continue = false)); Dispatcher.PushFrame(f); }
 static string Describe(NotifyCollectionChangedEventArgs e) => $"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex} old={Names(e.OldItems ?? Array.Empty<Row>())} new={Names(e.NewItems ?? Array.Empty<Row>())}";
 static void Run(string mode, string scenario, string? property) {
  var a = new Row("a",1); var b = new Row("b",1); var c = new Row("c",2);
  var v = new ListCollectionView(new ObservableCollection<Row>{a,b,c});
  var live = (ICollectionViewLiveShaping)v; var checks = 0;
  if (mode == "sort") { v.SortDescriptions.Add(new(nameof(Row.Key),ListSortDirection.Ascending)); live.IsLiveSorting = true; }
  if (mode == "filter") { v.Filter = o => {checks++; return ((Row)o).Key == 1;}; live.LiveFilteringProperties.Add(nameof(Row.Key)); live.IsLiveFiltering = true; }
  if (mode == "group") { v.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Key))); live.IsLiveGrouping = true; }
  var ev = new List<string>(); ((INotifyCollectionChanged)v).CollectionChanged += (_, e) => ev.Add(Describe(e));
  var groupEv = new List<string>(); if (mode == "group") foreach(CollectionViewGroup g in v.Groups!) ((INotifyCollectionChanged)g.Items).CollectionChanged += (_, e) => groupEv.Add($"{g.Name}:{Describe(e)}");
  var target = scenario == "excluded" ? c : scenario == "second-equal" ? b : a;
  checks = 0; var before = Names(v); var beforeGroups = mode == "group" ? Groups(v) : "";
  target.Notify(property); var immediate = Names(v); var ie = string.Join("|",ev); var ig = string.Join("|",groupEv); var ic = checks;
  Pump(); Console.WriteLine($"{mode}/{scenario}/property={property ?? "<null>"}: before={before}; groups={beforeGroups}; immediate={immediate}; immediateEvents=[{ie}]; immediateGroupEvents=[{ig}]; immediateChecks={ic}; pumped={Names(v)}; groups={ (mode == "group" ? Groups(v) : "") }; events=[{string.Join("|",ev)}]; groupEvents=[{string.Join("|",groupEv)}]; checks={checks}");
 }
 [STAThread] static void Main() { foreach(var mode in new[]{"sort","filter","group"}) foreach(var scenario in new[]{"first-equal","second-equal","excluded"}) foreach(var property in new string?[]{nameof(Row.Key),null,""}) Run(mode,scenario,property); }
}

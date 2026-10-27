using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Threading;

class Item : INotifyPropertyChanged {
 public string Id {get;set;} = "";
 int value; public int Value {get=>value;set {this.value=value; PropertyChanged?.Invoke(this,new(nameof(Value)));}}
 public void Notify(string? name) => PropertyChanged?.Invoke(this,new(name));
 public event PropertyChangedEventHandler? PropertyChanged;
 public override string ToString()=>Id+":"+Value;
}
class Dual : INotifyPropertyChanged {
 public string Id { get; init; } = "";
 int key; public int Key { get => key; set { key=value; PropertyChanged?.Invoke(this,new(nameof(Key))); } }
 bool visible=true; public bool Visible { get => visible; set { visible=value; PropertyChanged?.Invoke(this,new(nameof(Visible))); } }
 public event PropertyChangedEventHandler? PropertyChanged;
}
class Program {
 static string F(object? o)=>o?.ToString()??"null";
 static void Pump(){var frame=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false)); Dispatcher.PushFrame(frame);}
 static string State(ListCollectionView v)=>string.Join(",",v.Cast<object>());
 static string Groups(ListCollectionView v)=>v.Groups is null?"null":string.Join(";",v.Groups.Cast<CollectionViewGroup>().Select(g=>$"{g.Name}[{string.Join(',',g.Items.Cast<object>())}]"));
 static void ActionTry(string tag,Action a){try{a();Console.WriteLine(tag+"=ok");}catch(Exception e){Console.WriteLine(tag+"="+e.GetType().Name+":"+e.Message.Split('\n')[0]);}}
 [STAThread] static void Main(){
 var t=typeof(ListCollectionView); var i=typeof(ICollectionViewLiveShaping); Console.WriteLine("runtime="+System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
 Console.WriteLine("implements="+i.IsAssignableFrom(t)); var map=t.GetInterfaceMap(i);for(int n=0;n<map.InterfaceMethods.Length;n++)Console.WriteLine($"map={map.InterfaceMethods[n].Name}->{map.TargetMethods[n].DeclaringType!.Name}.{map.TargetMethods[n].Name};public={map.TargetMethods[n].IsPublic}");
 foreach(var p in i.GetProperties()) Console.WriteLine($"iface={p.Name}:{p.PropertyType};read={p.CanRead};write={p.CanWrite}");
 var v=new ListCollectionView(new ArrayList());var l=(ICollectionViewLiveShaping)v; var props=new List<string>();((INotifyPropertyChanged)v).PropertyChanged+=(s,e)=>props.Add(e.PropertyName??"null");
 Console.WriteLine($"default=cap:{l.CanChangeLiveSorting},{l.CanChangeLiveFiltering},{l.CanChangeLiveGrouping};live:{F(l.IsLiveSorting)},{F(l.IsLiveFiltering)},{F(l.IsLiveGrouping)};lists:{l.LiveSortingProperties.Count},{l.LiveFilteringProperties.Count},{l.LiveGroupingProperties.Count};same:{ReferenceEquals(l.LiveSortingProperties,l.LiveSortingProperties)},{ReferenceEquals(l.LiveSortingProperties,l.LiveFilteringProperties)}");
 foreach(var (name,set) in new (string,Action<bool?>)[]{("sort",x=>l.IsLiveSorting=x),("filter",x=>l.IsLiveFiltering=x),("group",x=>l.IsLiveGrouping=x)}){foreach(var x in new bool?[]{null,true,true,false,false,null}){props.Clear();ActionTry($"set-{name}-{F(x)}",()=>set(x));Console.WriteLine("props="+string.Join(',',props));}}
 foreach(var (name,list) in new[]{("sort",l.LiveSortingProperties),("filter",l.LiveFilteringProperties),("group",l.LiveGroupingProperties)}){list.CollectionChanged+=(s,e)=>Console.WriteLine($"list-event-{name}={e.Action};new:{e.NewStartingIndex};old:{e.OldStartingIndex}");ActionTry(name+"-null",()=>list.Add(null!));ActionTry(name+"-empty",()=>list.Add(""));ActionTry(name+"-dup1",()=>list.Add("Value"));ActionTry(name+"-dup2",()=>list.Add("Value"));Console.WriteLine(name+"-list="+string.Join(',',list.Select(x=>x??"<null>")));}
 Extras(); Isolation();
 foreach(var mode in new[]{"sort-inferred","sort-explicit","sort-other","filter-inferred","filter-explicit","group-inferred","group-explicit","sort-duplicate"}) Run(mode);
 }
 static void Isolation(){
  var a=new Dual{Id="a",Key=1}; var b=new Dual{Id="b",Key=2}; var c=new Dual{Id="c",Key=3};
  var view=new ListCollectionView(new ObservableCollection<Dual>{a,b,c}); view.Filter=o=>((Dual)o).Visible;
  view.SortDescriptions.Add(new SortDescription(nameof(Dual.Key),ListSortDirection.Ascending));
  var live=(ICollectionViewLiveShaping)view; live.IsLiveSorting=true;
  a.Visible=false; a.Key=4; Pump();
  Console.WriteLine("isolation-sort-only="+string.Join(',',view.Cast<Dual>().Select(x=>x.Id)));
  var d=new Dual{Id="a",Key=1}; var e=new Dual{Id="b",Key=2}; var f=new Dual{Id="c",Key=3};
  view=new ListCollectionView(new ObservableCollection<Dual>{d,e,f}); view.Filter=o=>((Dual)o).Visible;
  view.SortDescriptions.Add(new SortDescription(nameof(Dual.Key),ListSortDirection.Ascending));
  live=(ICollectionViewLiveShaping)view; live.LiveFilteringProperties.Add(nameof(Dual.Visible)); live.IsLiveFiltering=true;
  d.Key=4; e.Visible=false; Pump();
  Console.WriteLine("isolation-filter-only="+string.Join(',',view.Cast<Dual>().Select(x=>x.Id)));
 }
 static void Extras(){
 foreach(var kind in new[]{"sort","filter","group"}){var a=new Item{Id="a",Value=1};var b=new Item{Id="b",Value=3};var src=new ObservableCollection<Item>{a,b};var v=new ListCollectionView(src);var l=(ICollectionViewLiveShaping)v;if(kind=="sort")v.SortDescriptions.Add(new SortDescription("Value",ListSortDirection.Ascending));if(kind=="filter")v.Filter=o=>((Item)o).Value<3;if(kind=="group")v.GroupDescriptions.Add(new PropertyGroupDescription("Value"));var ev=new List<string>();((INotifyCollectionChanged)v).CollectionChanged+=(s,e)=>ev.Add(e.Action.ToString());((INotifyPropertyChanged)v).PropertyChanged+=(s,e)=>ev.Add("P:"+e.PropertyName);if(kind=="sort")l.IsLiveSorting=true;if(kind=="filter")l.IsLiveFiltering=true;if(kind=="group")l.IsLiveGrouping=true;Console.WriteLine($"{kind}-enable-events={string.Join('|',ev)}");ev.Clear();if(kind=="sort")l.LiveSortingProperties.Add("Value");if(kind=="filter")l.LiveFilteringProperties.Add("Value");if(kind=="group")l.LiveGroupingProperties.Add("Value");Console.WriteLine($"{kind}-addpath-events={string.Join('|',ev)}");ev.Clear();b.Value=0;Pump();Console.WriteLine($"{kind}-excluded-change={State(v)};events={string.Join('|',ev)}");ev.Clear();b.Notify(null);Pump();Console.WriteLine($"{kind}-null-inpc={State(v)};events={string.Join('|',ev)}");}
 }
 static void Run(string mode){var a=new Item{Id="a",Value=1};var b=new Item{Id="b",Value=2};var c=new Item{Id="c",Value=3};var src=new ObservableCollection<Item>{a,b,c};if(mode=="sort-duplicate")src.Insert(1,a);var v=new ListCollectionView(src);var l=(ICollectionViewLiveShaping)v;
 if(mode.StartsWith("sort")){v.SortDescriptions.Add(new SortDescription(nameof(Item.Value),ListSortDirection.Ascending));if(mode=="sort-explicit"||mode=="sort-duplicate")l.LiveSortingProperties.Add(nameof(Item.Value));if(mode=="sort-other")l.LiveSortingProperties.Add(nameof(Item.Id));l.IsLiveSorting=true;}
 if(mode.StartsWith("filter")){v.Filter=o=>((Item)o).Value<3;if(mode=="filter-explicit")l.LiveFilteringProperties.Add(nameof(Item.Value));l.IsLiveFiltering=true;}
 if(mode.StartsWith("group")){v.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Value)));if(mode=="group-explicit")l.LiveGroupingProperties.Add(nameof(Item.Value));l.IsLiveGrouping=true;}
 var ev=new List<string>();((INotifyCollectionChanged)v).CollectionChanged+=(s,e)=>ev.Add($"{e.Action}({e.OldStartingIndex}>{e.NewStartingIndex},{(e.OldItems?.Count??0)}>{(e.NewItems?.Count??0)})"); Console.WriteLine($"{mode}-before={State(v)};groups={Groups(v)}");a.Value=4;Console.WriteLine($"{mode}-immediate={State(v)};groups={Groups(v)};events={string.Join('|',ev)}");Pump();Console.WriteLine($"{mode}-pumped={State(v)};groups={Groups(v)};events={string.Join('|',ev)}");
 }
}

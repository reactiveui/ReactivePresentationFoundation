using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Threading;

class Item : INotifyPropertyChanged {
 public string Name {get;set;}=""; int _key; string _group="G"; bool _visible=true;
 public int Key {get=>_key;set{_key=value;PropertyChanged?.Invoke(this,new(nameof(Key)));}}
 public string Group {get=>_group;set{_group=value;PropertyChanged?.Invoke(this,new(nameof(Group)));}}
 public bool Visible {get=>_visible;set{_visible=value;PropertyChanged?.Invoke(this,new(nameof(Visible)));}}
 public event PropertyChangedEventHandler? PropertyChanged;
 public override string ToString()=>$"{Name}({Key},{Group},{Visible})";
}
class MultiGroup : GroupDescription {
 public override object GroupNameFromItem(object item,int level,CultureInfo culture) => new[]{"G","H"};
}
class Program {
 [STAThread] static void Main(){ foreach(var mode in new[]{"sort-same","sort-same-before","sort-other","sort-view","group","filter","mixed","mixed-group","mixed-filter","multi","dense","dense-existing"}) Run(mode); }
 static string Items(IList? l)=>l is null?"":string.Join(",",l.Cast<object>());
 static string Fmt(NotifyCollectionChangedEventArgs e)=>$"{e.Action} {e.OldStartingIndex}->{e.NewStartingIndex} [{Items(e.OldItems)}]->[{Items(e.NewItems)}]";
 static void Pump(int n){var frame=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false)); try{Dispatcher.PushFrame(frame);Console.WriteLine($"pump{n} OK");}catch(Exception e){Console.WriteLine($"pump{n} THREW {e.GetType().Name}: {e.Message}");}}
 static void State(ListCollectionView v,string phase){try{Console.WriteLine($"{phase} view=[{string.Join(",",v.Cast<object>())}] groups=[{(v.Groups is null?"none":string.Join(";",v.Groups.Cast<CollectionViewGroup>().Select(g=>$"{g.Name}:[{string.Join(",",g.Items.Cast<object>())}]")))}]");}catch(Exception e){Console.WriteLine($"{phase} state THREW {e.GetType().Name}: {e.Message}");}}
 static void Run(string mode){
  Console.WriteLine($"\n=== {mode} ===");
  var a=new Item{Name="a",Key=1};var b=new Item{Name="b",Key=2};var c=new Item{Name="c",Key=3};var d=new Item{Name="d",Key=4};
  var src=new ObservableCollection<Item>{a,b,c,d};var v=new ListCollectionView(src);var live=(ICollectionViewLiveShaping)v;
  bool sort=mode is not ("group" or "filter"); bool grouping=mode!="filter"; bool filter=mode is "filter" or "mixed" or "mixed-group" or "mixed-filter";
  if(sort){v.SortDescriptions.Add(new(nameof(Item.Key),ListSortDirection.Ascending));live.IsLiveSorting=true;}
  if(grouping){v.GroupDescriptions.Add(mode=="multi"?new MultiGroup():new PropertyGroupDescription(nameof(Item.Group)));live.IsLiveGrouping=mode is "group" or "mixed" or "mixed-group" or "mixed-filter";}
  if(filter){v.Filter=o=>((Item)o).Visible; live.LiveFilteringProperties.Add(nameof(Item.Visible));live.IsLiveFiltering=true;}
  bool changed=false; void Mutate(){if(changed)return; changed=true;
   try {if(mode=="sort-same"){Console.WriteLine("handler a.Key=7");a.Key=7;} else if(mode=="sort-same-before"){Console.WriteLine("handler a.Key=-1");a.Key=-1;} else if(mode is "group" or "mixed-group"){Console.WriteLine("handler b.Group=H");b.Group="H";} else if(mode=="mixed-filter"){Console.WriteLine("handler b.Visible=false");b.Visible=false;} else if(mode=="dense-existing"){Console.WriteLine("handler c.Key=7 (already dirty)");c.Key=7;} else if(mode=="filter"){Console.WriteLine("handler b.Visible=false");b.Visible=false;} else if(mode=="mixed"){Console.WriteLine("handler b.Visible=false; b.Group=H; b.Key=7");b.Visible=false;b.Group="H";b.Key=7;} else {Console.WriteLine("handler b.Key=7");b.Key=7;} Console.WriteLine("handler returned");}catch(Exception ex){Console.WriteLine($"handler THREW {ex.GetType().Name}: {ex.Message}");throw;}}
  if(grouping)foreach(CollectionViewGroup g in v.Groups!){var name=g.Name;((INotifyCollectionChanged)g.Items).CollectionChanged+=(_,e)=>{Console.WriteLine($"leaf {name} {Fmt(e)}");if(mode!="sort-view" && !changed)Mutate();};}
  ((INotifyCollectionChanged)v).CollectionChanged+=(_,e)=>{Console.WriteLine($"view {Fmt(e)}");if((mode=="sort-view" || mode=="filter")&&!changed)Mutate();};
  State(v,"before");
  try{if(mode=="group"){Console.WriteLine("a.Group=H");a.Group="H";}else if(mode=="filter"){Console.WriteLine("a.Visible=false");a.Visible=false;}else{Console.WriteLine("a.Key=5");a.Key=5;if(mode is "dense" or "dense-existing"){Console.WriteLine("c.Key=0; d.Key=6");c.Key=0;d.Key=6;}}Console.WriteLine("initial setters returned");}catch(Exception e){Console.WriteLine($"initial setter THREW {e.GetType().Name}: {e.Message}");}
  Pump(1);State(v,"after1");Pump(2);State(v,"after2");
 }
}

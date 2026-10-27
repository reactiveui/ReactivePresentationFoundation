using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

sealed class Item : INotifyPropertyChanged {
 public required string Id {get;init;} int value; public int Value { get=>value; set {this.value=value; PropertyChanged?.Invoke(this,new(nameof(Value)));} }
 public event PropertyChangedEventHandler? PropertyChanged;
 public override string ToString()=>Id+":"+Value;
}
class Program {
 static ListCollectionView v=null!; static List<CollectionViewGroup> known=null!; static int seq;
 static string Safe(Func<string> f){try{return f();}catch(Exception e){return "EX("+e.GetType().FullName+":"+e.Message.Replace('\n',' ').Replace('\r',' ')+")";}}
 static string ObjectName(object? x)=>x is null?"null":x is CollectionViewGroup g?"G("+g.Name+":"+g.GetType().FullName+")":x.ToString()!;
 static string Items(IList? x)=>x is null?"null":"["+string.Join(",",x.Cast<object?>().Select(ObjectName))+"]";
 static string Tree()=>v.Groups is null?"null":"["+string.Join(",",v.Groups.Cast<CollectionViewGroup>().Select(g=>g.Name+"#"+g.ItemCount+":"+Items(g.Items)))+"]";
 static string Known()=>"["+string.Join(",",known.Select(g=>g.Name+"#"+g.ItemCount+":"+Items(g.Items)))+"]";
 static string Indexed()=>"["+string.Join(",",Enumerable.Range(0,v.Count).Select(i=>ObjectName(v.GetItemAt(i))))+"]";
 static string Enumerated()=>"["+string.Join(",",v.Cast<object>().Select(ObjectName))+"]";
 static void Log(string ev){if(Environment.GetEnvironmentVariable("PROBE_PASSIVE")=="1"){Console.WriteLine($"{++seq:D2} {ev}");return;} Console.WriteLine($"{++seq:D2} {ev} | count={Safe(()=>v.Count.ToString())};pos={Safe(()=>v.CurrentPosition.ToString())};current={Safe(()=>ObjectName(v.CurrentItem))};indexed={Safe(Indexed)};enum={Safe(Enumerated)};tree={Safe(Tree)};known={Safe(Known)}");}
 static string Event(NotifyCollectionChangedEventArgs e)=>$"{e.GetType().FullName} {e.Action} oldIndex={e.OldStartingIndex} newIndex={e.NewStartingIndex} old={Items(e.OldItems)} new={Items(e.NewItems)}";
 static void Watch(CollectionViewGroup g){if(known.Contains(g))return;known.Add(g);((INotifyCollectionChanged)g.Items).CollectionChanged+=(s,e)=>Log("group("+g.Name+").Items "+Event(e));((INotifyPropertyChanged)g).PropertyChanged+=(s,e)=>Log("group("+g.Name+").PropertyChanged "+e.GetType().FullName+" "+e.PropertyName);}
 static void Pump(){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);}
 static void Run(string name,int target,string current){
  Console.WriteLine("CASE "+name);seq=0;known=new();var a=new Item{Id="a",Value=1};var b=new Item{Id="b",Value=2};var c=new Item{Id="c",Value=3};var src=new ObservableCollection<Item>{a,b,c};v=new ListCollectionView(src);v.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Value)));((ICollectionViewLiveShaping)v).IsLiveGrouping=true;v.MoveCurrentTo(current=="a"?a:b);
  foreach(CollectionViewGroup g in v.Groups!) Watch(g);
  ((INotifyCollectionChanged)v.Groups!).CollectionChanged+=(s,e)=>{if(e.NewItems!=null)foreach(var o in e.NewItems)if(o is CollectionViewGroup g)Watch(g);Log("Groups "+Event(e));};
  ((INotifyCollectionChanged)v).CollectionChanged+=(s,e)=>Log("view.CollectionChanged "+Event(e));
  ((INotifyPropertyChanged)v).PropertyChanged+=(s,e)=>Log("view.PropertyChanged "+e.GetType().FullName+" "+e.PropertyName);
  v.CurrentChanging+=(s,e)=>Log("view.CurrentChanging "+e.GetType().FullName+" cancelable="+e.IsCancelable);
  v.CurrentChanged+=(s,e)=>Log("view.CurrentChanged "+e.GetType().FullName);
  Log("before");a.Value=target;Log("immediate");Pump();Log("pumped");
 }
 [STAThread] static void Main(){Run("new-current-a",4,"a");Run("new-current-b",4,"b");Run("existing-current-a",2,"a");Run("existing-current-b",2,"b");}
}

using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Threading;
using System.Windows.Data;
using System.Windows.Threading;

class Item { public string Name { get; set; } = "new"; public override string ToString()=>Name; }
class Program {
 [STAThread] static void Main() {
  Console.WriteLine($"Runtime {Environment.Version}");
  foreach(var trigger in new[]{"view-direct", "view-queued", "view-queued-one", "source-before", "source-after"}) Run(trigger);
 }
 static void Run(string trigger) {
  Console.WriteLine("=== " + trigger);
  var coll = new ObservableCollection<Item> { new Item{Name="A"} }; var gate = new object();
  ListCollectionView? view = null; bool armed=false, attempted=false;
  void Log(string text) { try { Console.WriteLine($"{text} [thread={Environment.CurrentManagedThreadId}; source={string.Join(',',coll)}; view={string.Join(',',view?.Cast<object>() ?? Array.Empty<object>())}; adding={view?.IsAddingNew}; current={view?.CurrentItem}; pos={view?.CurrentPosition}]"); } catch(Exception ex) { Console.WriteLine($"{text} log exception {ex.GetType().Name}: {ex.Message}"); } }
  void Cancel(string from) { if(!armed||attempted) return; attempted=true; Log(from+" cancel begin"); try { view!.CancelNew(); Log(from+" cancel returned"); } catch(Exception ex) { Log(from+" cancel threw " + ex.GetType().Name+": "+ex.Message); } }
  NotifyCollectionChangedEventHandler source = (s,e)=> { Log("source " + e.Action+" " + e.NewItems?[0]); if(trigger.StartsWith("source")) Cancel("source"); };
  if(trigger=="source-before") coll.CollectionChanged+=source;
  BindingOperations.EnableCollectionSynchronization(coll,gate);
  view=(ListCollectionView)CollectionViewSource.GetDefaultView(coll);
  if(trigger!="source-before") coll.CollectionChanged+=source;
  ((INotifyCollectionChanged)view).CollectionChanged += (s,e)=> { Log("view " + e.Action+" "+(e.NewItems?[0]??e.OldItems?[0])); if(trigger.StartsWith("view")) Cancel("view"); };
  view.CurrentChanging += (s,e)=>Log("current changing"); view.CurrentChanged += (s,e)=>Log("current changed");
  var added = (Item)view.AddNew(); added.Name="N"; Log("after AddNew"); armed=true;
  try {
   if(trigger.StartsWith("view-queued")) { var t=new Thread(()=>{ lock(gate) { try { coll.Add(new(){Name="B"}); if(trigger!="view-queued-one") coll.Add(new(){Name="C"}); }catch(Exception ex){Console.WriteLine("worker threw "+ex.GetType().Name+": "+ex.Message);} } }); t.Start(); t.Join(); Log("before pump"); var frame=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(()=>frame.Continue=false)); Dispatcher.PushFrame(frame); }
   else { lock(gate) coll.Add(new(){Name="B"}); }
   Log("after operation");
  } catch(Exception ex) { Log("outer threw "+ex.GetType().Name+": "+ex.Message); }
  var f=new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>f.Continue=false)); try { Dispatcher.PushFrame(f); } catch(Exception ex) { Log("pump threw "+ex.GetType().Name+": "+ex.Message); } Log("final");
  BindingOperations.DisableCollectionSynchronization(coll);
 }
}

using System.Reflection;
using System.Windows;

namespace LayoutAdmission
{
 public static class Caller
 {
  public static int Control() => new FrameworkElement().CheckAccess() ? 31 : 0;
  public static int MeasureArrange() => Check("measure-arrange");
  public static int CachedResourceMeasure() => Check("cached-resource");
  public static int CollapsedResourceMeasure() => Check("collapsed-resource");
  public static int ValidArrangeOnly() => Check("valid-arrange");
  public static int InvalidArrange() => Check("invalid-arrange");
  public static int FailureRecovery() => Check("failure-recovery");
  public static int ForeignThreadFresh() => Check("foreign-fresh");
  public static int ForeignThreadDirty() => Check("foreign-dirty");
  private static int Check(string scenario) { _=RefreshAuthorityCalls.Observe(scenario);return 31; }
 }
}

// Observation payloads describe RPF behavior, including explicitly labeled private-state diagnostics.
// No native WPF runtime ordering is asserted by these source-compatible callers.
public static class RefreshAuthorityCalls
{
 private static readonly Size Available=new(100,80);
 private static readonly Rect Final=new(2,3,100,80);
 public static object Observe(string scenario)
 {
  var log=new List<string>();
  var element=new ProbeElement(log);
  var resource=new ProbeResources(log);
  resource[typeof(ProbeElement)]=new Style(typeof(ProbeElement));
  element.Resources.MergedDictionaries.Add(resource);
  element.Initialized+=(_,_)=>log.Add("initialized");
  if(scenario=="foreign-fresh") return Foreign(element,resource,log,false);
  if(scenario=="foreign-dirty") return Foreign(element,resource,log,true);
  element.Measure(availableSize:Available);
  element.Arrange(finalRect:Final);
  var initialMeasures=element.Measures;
  var initialArranges=element.Arranges;
  var initialReads=resource.Reads;
  var initialLog=log.ToArray();
  switch(scenario)
  {
   case "measure-arrange": break;
   case "cached-resource":
    resource.Cache=false;
    AdvanceVersionOnForeignThread();
    element.Measure(availableSize:Available);
    element.Measure(availableSize:Available);
    break;
   case "collapsed-resource":
    element.Visibility=Visibility.Collapsed;
    element.Measure(availableSize:Available);
    initialMeasures=element.Measures;
    initialReads=resource.Reads;
    resource.Cache=false;
    AdvanceVersionOnForeignThread();
    element.Measure(availableSize:Available);
    element.Measure(availableSize:Available);
    break;
   case "valid-arrange":
    AdvanceVersionOnForeignThread();
    element.Arrange(finalRect:Final);
    break;
   case "invalid-arrange":
    AdvanceVersionOnForeignThread();
    element.InvalidateMeasure();
    element.Arrange(finalRect:Final);
    break;
   case "failure-recovery":
    resource.Cache=false;
    AdvanceVersionOnForeignThread();
    resource.ThrowOnce=true;
    Exception? first=null;
    try { element.Measure(availableSize:Available); } catch(Exception failure) {first=failure;}
    if(!ReferenceEquals(first,resource.Failure)) throw new InvalidOperationException("Original resource failure was not propagated.");
    element.Measure(availableSize:Available);
    break;
   default: throw new ArgumentOutOfRangeException(nameof(scenario));
  }
  if(scenario=="measure-arrange" && (element.Measures!=1 || element.Arranges!=1 || !element.IsMeasureValid || !element.IsArrangeValid)) throw new InvalidOperationException("Canonical FE override control failed.");
  return new {scenario,ownerThread=Environment.CurrentManagedThreadId,initialMeasures,initialArranges,initialReads,initialLog,measures=element.Measures,arranges=element.Arranges,reads=resource.Reads,resourceThreads=resource.Threads.ToArray(),desired=new[]{element.DesiredSize.Width,element.DesiredSize.Height},render=new[]{element.RenderSize.Width,element.RenderSize.Height},element.IsMeasureValid,element.IsArrangeValid,log=log.ToArray()};
 }
 private static object Foreign(ProbeElement element,ProbeResources resource,List<string> log,bool dirty)
 {
  if(dirty) {element.Measure(Available);element.Arrange(Final);AdvanceVersionOnForeignThread();}
  var before=State(element);
  var owner=Environment.CurrentManagedThreadId;
  var reads=resource.Reads;
  Exception? measureError=null;
  Exception? arrangeError=null;
  var foreign=0;
  var access=true;
  var thread=new Thread(()=>{
   foreign=Environment.CurrentManagedThreadId;
   access=element.CheckAccess();
   try{element.Measure(availableSize:Available);}catch(Exception failure){measureError=failure;}
   try{element.Arrange(finalRect:Final);}catch(Exception failure){arrangeError=failure;}
  }){IsBackground=true};
  thread.Start();
  if(!thread.Join(TimeSpan.FromSeconds(10))) throw new TimeoutException();
  var after=State(element);
  if(access || foreign==owner || measureError is not InvalidOperationException || arrangeError is not InvalidOperationException || resource.Reads!=reads) throw new InvalidOperationException("Foreign-thread rejection/control failed.");
  var afterForeignReads=resource.Reads;
  var afterForeignMeasures=element.Measures;
  var afterForeignArranges=element.Arranges;
  element.Measure(Available);
  element.Arrange(Final);
  return new {scenario=dirty?"foreign-dirty":"foreign-fresh",ownerThread=owner,foreignThread=foreign,access,measureError=measureError.GetType().FullName,arrangeError=arrangeError.GetType().FullName,resourceReadsDuringForeignCall=afterForeignReads-reads,afterForeignMeasures,afterForeignArranges,privateRpfDiagnosticBefore=before,privateRpfDiagnosticAfter=after,recoveredMeasureValid=element.IsMeasureValid,recoveredArrangeValid=element.IsArrangeValid,log=log.ToArray()};
 }
 private static object State(FrameworkElement element)
 {
  // Missing fields on a native runtime are reported as null rather than inferred.
  object? Read(string name)=>typeof(FrameworkElement).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(element);
  return new {resourceSubscription=Read("_resourceSubscription"),resourcesResolved=Read("_resourcesResolved"),refreshingResources=Read("_refreshingResources"),resourceExpressionsChanged=Read("_resourceExpressionsChanged")};
 }
 private static void AdvanceVersionOnForeignThread()
 {
  Exception? error=null;
  var thread=new Thread(()=>{try{var unrelated=new ResourceDictionary();unrelated["unrelated-layout-version"]=1;}catch(Exception failure){error=failure;}}){IsBackground=true};
  thread.Start();
  if(!thread.Join(TimeSpan.FromSeconds(10)))throw new TimeoutException();
  if(error is not null)throw new InvalidOperationException("Unrelated dictionary mutation failed.",error);
 }
 private sealed class ProbeElement(List<string> log):FrameworkElement
 {
  public int Measures {get;private set;}
  public int Arranges {get;private set;}
  protected override Size MeasureOverride(Size availableSize){Measures++;log.Add("measure");return new(11,13);}
  protected override Size ArrangeOverride(Size finalSize){Arranges++;log.Add("arrange");return finalSize;}
 }
 private sealed class ProbeResources(List<string> log):ResourceDictionary
 {
  public int Reads {get;private set;}
  public bool Cache {get;set;}=true;
  public bool ThrowOnce {get;set;}
  public Exception Failure {get;}=new InvalidOperationException("resource probe");
  public List<int> Threads {get;}=[];
#nullable disable annotations
  protected override void OnGettingValue(object key,ref object value,out bool canCache)
#nullable restore annotations
  {
   Reads++;Threads.Add(Environment.CurrentManagedThreadId);log.Add("resource");canCache=Cache;
   if(ThrowOnce){ThrowOnce=false;throw Failure;}
  }
 }
}

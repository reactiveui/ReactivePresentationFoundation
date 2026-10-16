using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Windows;
using System.Windows.Controls;

public static class RefreshAuthorityCalls
{
 private static readonly Size Available=new(100,80);
 private static readonly Rect Final=new(2,3,100,80);
 private static object? _sink;
 public static object Measure(string name)
 {
  var element=new Element();
  element.Measure(Available);element.Arrange(Final);
  Action operation=name switch
  {
   "element-construction"=>static()=>_sink=new Element(),
   "cached-measure"=>()=>element.Measure(availableSize:Available),
   "invalid-measure"=>()=>{element.InvalidateMeasure();element.Measure(availableSize:Available);},
   "cached-arrange"=>()=>element.Arrange(finalRect:Final),
   "invalid-arrange"=>()=>{element.InvalidateArrange();element.Arrange(finalRect:Final);},
   "allocation-control"=>static()=>_sink=new byte[4096],
   _=>throw new ArgumentOutOfRangeException(nameof(name))
  };
  var owner=Environment.CurrentManagedThreadId;
  var coldBytes=GC.GetAllocatedBytesForCurrentThread();var coldTicks=Stopwatch.GetTimestamp();
  operation();
  coldTicks=Stopwatch.GetTimestamp()-coldTicks;coldBytes=GC.GetAllocatedBytesForCurrentThread()-coldBytes;
  for(var index=0;index<1024;index++)operation();
  var initialMeasures=element.MeasureCount;var initialArranges=element.ArrangeCount;
  var bytes=GC.GetAllocatedBytesForCurrentThread();var ticks=Stopwatch.GetTimestamp();
  for(var index=0;index<4096;index++)operation();
  ticks=Stopwatch.GetTimestamp()-ticks;bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
  return new{name,coldBytes,coldTicks,iterations=4096,bytesPerOperation=bytes/4096D,elapsedTicks=ticks,frequency=Stopwatch.Frequency,sameThread=owner==Environment.CurrentManagedThreadId,measureCallbacks=element.MeasureCount-initialMeasures,arrangeCallbacks=element.ArrangeCount-initialArranges,desiredWidth=element.DesiredSize.Width,desiredHeight=element.DesiredSize.Height,sinkAlive=_sink is not null};
 }
 public static object ControlOverrides()
 {
  var element=new DerivedControl();
  element.Measure(availableSize:Available);element.Arrange(finalRect:Final);
  return new{scope="Existing RPF protected-Core dispatch observation; PhaseA does not correct independent PhaseB debt",element.MeasureCount,element.ArrangeCount,desiredWidth=element.DesiredSize.Width,desiredHeight=element.DesiredSize.Height,renderWidth=element.RenderSize.Width,renderHeight=element.RenderSize.Height,element.IsMeasureValid,element.IsArrangeValid};
 }
 public static object NegativeBinary(string path)
 {
  var context=AssemblyLoadContext.GetLoadContext(typeof(RefreshAuthorityCalls).Assembly)??throw new InvalidOperationException();
  var assembly=context.LoadFromAssemblyPath(Path.GetFullPath(path));
  var observations=new List<object>();
  foreach(var name in new[]{"LayoutAdmissionNegative.PublicMeasureOverride","LayoutAdmissionNegative.PublicArrangeOverride"})
  {
   try
   {
    var type=assembly.GetType(name,true)!;
    var element=(UIElement)Activator.CreateInstance(type)!;
    element.Measure(availableSize:Available);element.Arrange(finalRect:Final);
    observations.Add(new{name,loaded=true,error=(string?)null,element.IsMeasureValid,element.IsArrangeValid});
   }
   catch(Exception error){observations.Add(new{name,loaded=false,error=error.GetType().FullName});}
  }
  return observations;
 }
 public static object ForeignSubscriptionEffect()
 {
  var owner=Environment.CurrentManagedThreadId;
  var element=new Element();
  var resources=new CallbackResources();
  resources[typeof(Element)]=new Style(typeof(Element));
  element.Resources.MergedDictionaries.Add(resources);
  var before=resources.Reads;
  Exception? failure=null;var foreign=0;
  var thread=new Thread(()=>{foreign=Environment.CurrentManagedThreadId;try{element.Measure(Available);}catch(Exception error){failure=error;}}){IsBackground=true};
  thread.Start();if(!thread.Join(TimeSpan.FromSeconds(10)))throw new TimeoutException();
  var afterRejected=resources.Reads;var foreignMeasures=element.MeasureCount;
  var unrelated=new ResourceDictionary();unrelated["layout-subscription-causality"]=1;
  var afterOwnerEvent=resources.Reads;
  element.Measure(Available);element.Arrange(Final);
  if(owner==foreign || failure is not InvalidOperationException || afterRejected!=before || foreignMeasures!=0)throw new InvalidOperationException("Foreign-thread rejection control failed.");
  return new{ownerThread=owner,foreignThread=foreign,error=failure.GetType().FullName,before,afterRejected,afterOwnerEvent,resourceThreads=resources.Threads.ToArray(),ownerRecovered=element.IsMeasureValid&&element.IsArrangeValid};
 }
 private sealed class CallbackResources:ResourceDictionary
 {
  public int Reads{get;private set;}
  public List<int> Threads{get;}=[];
#nullable disable annotations
  protected override void OnGettingValue(object key,ref object value,out bool canCache)
#nullable restore annotations
  {Reads++;Threads.Add(Environment.CurrentManagedThreadId);canCache=false;}
 }
 private sealed class Element:FrameworkElement
 {
  public int MeasureCount{get;private set;}
  public int ArrangeCount{get;private set;}
  protected override Size MeasureOverride(Size availableSize){MeasureCount++;return new(11,13);}
  protected override Size ArrangeOverride(Size finalSize){ArrangeCount++;return finalSize;}
 }
 private sealed class DerivedControl:Control
 {
  public int MeasureCount{get;private set;}
  public int ArrangeCount{get;private set;}
  protected override Size MeasureOverride(Size availableSize){MeasureCount++;return new(17,19);}
  protected override Size ArrangeOverride(Size finalSize){ArrangeCount++;return finalSize;}
 }
}

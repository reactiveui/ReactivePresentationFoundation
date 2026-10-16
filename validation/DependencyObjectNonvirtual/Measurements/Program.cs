using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

const int iterations=20000;
const int warmup=20000;
var property=DependencyProperty.Register("MeasuredValue",typeof(int),typeof(DependencyObject),new PropertyMetadata(0));
object first=31;object second=32;
var owner=new DependencyObject();
owner.SetValue(property,first);
var changing=new DependencyObject();
changing.SetValue(property,first);
var toggle=false;
var current=new DependencyObject();
current.SetValue(property,first);
current.SetCurrentValue(property,second);
var element=new TextBlock();
element.Resources["message"]="measured";
element.SetResourceReference(TextBlock.TextProperty,"message");
_ = element.GetValue(TextBlock.TextProperty);
var macro=new DependencyObject[256];
for(var index=0;index<macro.Length;index++){macro[index]=new();macro[index].SetValue(property,first);}
var sink=0;
var samples=new[] {
 Measure("construct",static ()=>GC.KeepAlive(new DependencyObject())),
 Measure("read",()=>GC.KeepAlive(owner.GetValue(property))),
 Measure("write-same",()=>owner.SetValue(property,first)),
 Measure("write-changing",()=>{toggle=!toggle;changing.SetValue(property,toggle?second:first);}),
 Measure("current",()=>current.SetCurrentValue(property,second)),
 Measure("resource-read",()=>GC.KeepAlive(element.GetValue(TextBlock.TextProperty))),
 Measure("macro-256-reads",()=>{foreach(var item in macro){sink+=(int)item.GetValue(property);}})
};
var before=GC.GetAllocatedBytesForCurrentThread();
GC.KeepAlive(new byte[8192]);
var positive=GC.GetAllocatedBytesForCurrentThread()-before;
Console.WriteLine(JsonSerializer.Serialize(new{iterations,warmup,positiveBytes=positive,sink,stopwatchFrequency=Stopwatch.Frequency,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,timingClaim="Shared-host diagnostic only; no CPU ratio or WPF speed claim",samples},new JsonSerializerOptions{WriteIndented=true}));
return positive>0?0:1;
static Sample Measure(string name,Action action)
{
 _=GC.GetAllocatedBytesForCurrentThread();_=Stopwatch.GetTimestamp();
 Run(action,warmup);
 var begin=GC.GetAllocatedBytesForCurrentThread();
 var start=Stopwatch.GetTimestamp();
 Run(action,iterations);
 var elapsed=Stopwatch.GetTimestamp()-start;
 var bytes=GC.GetAllocatedBytesForCurrentThread()-begin;
 return new(name,iterations,bytes,(double)bytes/iterations,elapsed);
}
static void Run(Action action,int count){for(var index=0;index<count;index++){action();}}
internal sealed record Sample(string Name,int Iterations,long Bytes,double BytesPerOperation,long ElapsedTicks);

using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using VisualDeclaredFixture;

const int depth = 128;
const int warmup = 20_000;
const int iterations = 20_000;
TreeVisual root = new();
TreeVisual sibling = new();
TreeVisual detached = new();
var leaf = root;
for(var index=0;index<depth;index++)
{
    TreeVisual next = new();
    leaf.Append(next);
    leaf=next;
}
root.Append(sibling);
Viewport3DVisual viewport = new();
ModelVisual3D model = new();
ModelVisual3D modelLeaf = new();
root.Append(viewport);
viewport.Children.Add(model);
model.Children.Add(modelLeaf);
var cases=new (string Name,Func<bool> Query)[]
{
    ("ancestor-depth128",()=>root.IsAncestorOf(leaf)),
    ("descendant-depth128",()=>leaf.IsDescendantOf(root)),
    ("common-siblings-depth128",()=>ReferenceEquals(leaf.FindCommonVisualAncestor(sibling),root)),
    ("common-root-to-deep",()=>ReferenceEquals(root.FindCommonVisualAncestor(leaf),root)),
    ("common-disconnected",()=>leaf.FindCommonVisualAncestor(detached) is null),
    ("mixed-viewport-ancestor",()=>root.IsAncestorOf(modelLeaf)),
    ("mixed-viewport-common",()=>ReferenceEquals(sibling.FindCommonVisualAncestor(modelLeaf),root)),
    ("provisional-self",()=>root.IsAncestorOf(root)&&ReferenceEquals(root.FindCommonVisualAncestor(root),root)),
    ("manual-reference-walk",()=>ManualAncestor(root,leaf)),
};
var samples=new List<Sample>();
_ = GC.GetAllocatedBytesForCurrentThread();
_ = Stopwatch.GetTimestamp();
foreach(var item in cases)
{
    var calibration=Measure(item.Query,warmup);
    if(calibration.Successes!=warmup)throw new InvalidOperationException("Warm query returned the wrong identity: "+item.Name);
    var measured=Measure(item.Query,iterations);
    samples.Add(new(item.Name,iterations,measured.Successes,measured.Bytes,measured.Ticks,calibration.Bytes));
}
var positiveBefore=GC.GetAllocatedBytesForCurrentThread();
byte[] positive=new byte[8192];
var positiveBytes=GC.GetAllocatedBytesForCurrentThread()-positiveBefore;
GC.KeepAlive(positive);
var passed=samples.All(sample=>sample.Bytes==0&&sample.Successes==sample.Iterations)&&positiveBytes>=positive.Length;
Console.WriteLine(JsonSerializer.Serialize(new{passed,depth,warmup,iterations,positiveBytes,stopwatchFrequency=Stopwatch.Frequency,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,cpuTimingClaim="Shared-host diagnostic samples only; no WPF speed comparison or CPU guarantee",samples},new JsonSerializerOptions{WriteIndented=true}));
return passed?0:1;

static bool ManualAncestor(Visual ancestor,DependencyObject descendant)
{
    for(DependencyObject? node=descendant;node is not null;node=VisualTreeHelper.GetParent(node))if(ReferenceEquals(node,ancestor))return true;
    return false;
}
static (int Successes,long Bytes,long Ticks) Measure(Func<bool> query,int iterations)
{
    var start=Stopwatch.GetTimestamp();
    var before=GC.GetAllocatedBytesForCurrentThread();
    var successes=0;
    for(var index=0;index<iterations;index++)if(query())successes++;
    var bytes=GC.GetAllocatedBytesForCurrentThread()-before;
    return(successes,bytes,Stopwatch.GetTimestamp()-start);
}
internal sealed record Sample(string Name,int Iterations,int Successes,long Bytes,long ElapsedTicks,long WarmupBytes);

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var loader = new RpfLoadContext(Path.GetFullPath(args[0]));
var core = loader.LoadFromAssemblyPath(Path.Combine(Path.GetFullPath(args[0]), "PresentationCore.dll"));
var group = Activator.CreateInstance(core.GetType("System.Windows.Media.GeometryGroup", true)!)!;
var ellipse = Activator.CreateInstance(core.GetType("System.Windows.Media.EllipseGeometry", true)!)!;
var children = group.GetType().GetProperty("Children")!.GetValue(group)!;
children.GetType().GetMethod("Add")!.Invoke(children, [ellipse]);
var query = (Func<bool>)group.GetType().GetMethod("IsEmpty")!.CreateDelegate(typeof(Func<bool>), group);
const int warmup = 32;
const int iterations = 256;
for(var index = 0; index < warmup; index++)_ = query();
var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
var start = Stopwatch.GetTimestamp();
var result = true;
for(var index = 0; index < iterations; index++)result &= query();
var elapsed = Stopwatch.GetElapsedTime(start);
var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
if(result)throw new InvalidOperationException("A zero-radius ellipse is structurally nonempty.");
Console.WriteLine(JsonSerializer.Serialize(new { scenario = "GeometryGroup.IsEmpty with one zero-radius ellipse", iterations, result, allocatedBytes = allocated, elapsedNanoseconds = elapsed.TotalNanoseconds, runtime = Environment.Version.ToString(), coreIdentity = core.FullName }, new JsonSerializerOptions { WriteIndented = true }));

sealed class RpfLoadContext(string directory) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}

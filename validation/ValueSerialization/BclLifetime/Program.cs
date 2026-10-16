// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;

AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
using var ready = new ManualResetEventSlim();
using var release = new ManualResetEventSlim();
WeakReference[]? weak = null;
Exception? error = null;
var mode = args[2];
var thread = new Thread(() => { try { weak = Exercise(Path.GetFullPath(args[1]), mode); } catch (Exception caught) { error = caught; } finally { ready.Set(); } release.Wait(TimeSpan.FromSeconds(10)); }) { IsBackground = true };
thread.Start();
var joined = false;
try
{
    if (!ready.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("The BCL control worker did not finish setup.");
    for(var attempt=0;attempt<12;attempt++){ GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
    Console.WriteLine(JsonSerializer.Serialize(new { mode, alive=weak?.Select(item=>item.IsAlive).ToArray(), error=error?.ToString(), threadAlive=thread.IsAlive }));
}
finally { release.Set(); joined = thread.Join(TimeSpan.FromSeconds(10)); }
if (!joined) throw new TimeoutException("The BCL control worker did not finish.");

[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference[] Exercise(string path, string mode)
{
    var context = new ProbeContext();
    var assembly = context.LoadFromAssemblyPath(path);
    using(context.EnterContextualReflection())
    {
        var type = assembly.GetType("ValueSerializerPlugin.PluginValue", true) ?? throw new InvalidOperationException();
        var converted = assembly.GetType("ValueSerializerPlugin.ConvertedValue", true) ?? throw new InvalidOperationException();
        if (mode is "attributes" or "refresh" or "assembly" or "module") _ = TypeDescriptor.GetAttributes(type);
        if (mode is "converter" or "refresh" or "assembly" or "module") _ = TypeDescriptor.GetConverter(converted);
        if (mode == "reflection") _ = type.GetCustomAttributesData();
        if (mode == "refresh") { TypeDescriptor.Refresh(type); TypeDescriptor.Refresh(converted); }
        if (mode == "assembly") TypeDescriptor.Refresh(assembly);
        if (mode == "module") TypeDescriptor.Refresh(type.Module);
        var weak = new[] { new WeakReference(context), new WeakReference(type), new WeakReference(converted) };
        context.Unload();
        return weak;
    }
}

internal sealed class ProbeContext() : AssemblyLoadContext(isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name) => name.Name == "System.Xaml" ? AssemblyLoadContext.Default.Assemblies.Single(item=>item.GetName().Name == "System.Xaml") : null;
}

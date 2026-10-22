// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text.Json;

var context = new BootstrapContext(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), args[3] == "missing");
var platform = context.LoadFromAssemblyName(new AssemblyName("RPF.Platform.Rust"));
platform.GetType("RPF.Platform.Rust.RustWpfBootstrap", true)!.GetMethod("Initialize")!.Invoke(null, null);
var library = context.LoadFromAssemblyPath(Path.GetFullPath(args[2]));
var source = Activator.CreateInstance(library.GetType("OrdinarySource", true)!)!;
var scale = (double)source.GetType().GetProperty("PixelsPerDip")!.GetValue(source)!;
var published = (double)AppContext.GetData("RPF.Text.SystemPixelsPerDip")!;
bool? legacyExportPresent = null;
if (args[3] == "legacy")
{
    var handle = NativeLibrary.Load(Path.Combine(Path.GetFullPath(args[1]), "librpf_window.so"));
    legacyExportPresent = NativeLibrary.TryGetExport(handle, "rpf_window_system_scale", out _);
}
if (scale != 1 || published != 1 || legacyExportPresent == true)
{
    throw new InvalidOperationException("Optional native-export fallback failed.");
}
Console.WriteLine(JsonSerializer.Serialize(new { success = true, mode = args[3], sourceScale = scale, publishedScale = published, legacyExportPresent }));

sealed class BootstrapContext(string directory, string platformDirectory, bool missing) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var root = name.Name == "RPF.Platform.Rust" ? platformDirectory : directory;
        var path = Path.Combine(root, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    protected override nint LoadUnmanagedDll(string name)
    {
        if (missing && name == "rpf_window")
        {
            throw new DllNotFoundException("Controlled missing optional native window backend.");
        }

        return 0;
    }
}

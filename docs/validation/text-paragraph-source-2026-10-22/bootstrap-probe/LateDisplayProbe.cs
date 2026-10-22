// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var loader = new ProbeContext(Path.GetFullPath(args[0]));
var platform = loader.LoadFromAssemblyName(new AssemblyName("RPF.Platform.Rust"));
var initialize = platform.GetType("RPF.Platform.Rust.RustWpfBootstrap", true)!.GetMethod("Initialize")!;
var query = platform.GetType("RPF.Platform.Rust.NativeMethods", true)!.GetMethod("GetSystemScale", BindingFlags.Static | BindingFlags.NonPublic)!;
object?[] output = [0D];
var beforeStatus = (int)query.Invoke(null, output)!;
initialize.Invoke(null, null);
var caller = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var sourceType = caller.GetType("OrdinarySource", true)!;
var pixels = sourceType.GetProperty("PixelsPerDip")!;
var early = Activator.CreateInstance(sourceType)!;
if (beforeStatus != -4 || (double)pixels.GetValue(early)! != 1)
{
    throw new InvalidOperationException("Fixture display must initially be unavailable.");
}
using var server = Process.Start(new ProcessStartInfo("/usr/bin/Xvfb")
{
    ArgumentList = { args[2], "-screen", "0", "128x128x24", "-nolisten", "tcp", "-noreset", "-dpi", "144" },
    UseShellExecute = false,
})!;
try
{
    bool ready = false;
    for (int attempt = 0; attempt < 100 && !server.HasExited; attempt++)
    {
        using var resources = Process.Start(new ProcessStartInfo("/usr/bin/xrdb")
        {
            ArgumentList = { "-display", args[2], "-merge" }, RedirectStandardInput = true,
            RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false,
        })!;
        resources.StandardInput.Write("Xft.dpi: 144\n");
        resources.StandardInput.Close();
        if (resources.WaitForExit(2000) && resources.ExitCode == 0)
        {
            ready = true;
            break;
        }
        Thread.Sleep(25);
    }
    if (!ready) throw new InvalidOperationException("Fixture X server did not become ready.");
    output[0] = 0D;
    var afterStatus = (int)query.Invoke(null, output)!;
    initialize.Invoke(null, null);
    var late = Activator.CreateInstance(sourceType)!;
    var observed = (double)pixels.GetValue(late)!;
    var preserved = (double)pixels.GetValue(early)!;
    if (afterStatus != 0 || (double)output[0]! != 1.5 || observed != 1.5 || preserved != 1)
        throw new InvalidOperationException($"Native late-display DPI failed: status={afterStatus}, native={output[0]}, late={observed}, early={preserved}.");
    Console.WriteLine(JsonSerializer.Serialize(new { success = true, beforeStatus, afterStatus, nativeScale = output[0], lateSourceScale = observed, earlySourceScale = preserved, fixture = "isolated Xvfb with Xft.dpi 144", noApplicationWindowCreated = true }));
}
finally
{
    if (!server.HasExited) server.Kill();
    server.WaitForExit();
}

sealed class ProbeContext(string directory) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var file = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(file) ? LoadFromAssemblyPath(file) : null;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

namespace RPF.Validation.DispatcherYieldParityV865.BinaryCaller;

/// <summary>Runs an unchanged genuine reference caller using an isolated product facade.</summary>
internal static class Program
{
    /// <summary>Exercises the genuine caller or deliberately refuses a missing facade control.</summary>
    /// <param name="args">The isolated runtime directory and genuine caller assembly.</param>
    /// <returns>Zero after successful binary continuation execution.</returns>
    internal static int Main(string[] args)
    {
        var runtime = Path.GetFullPath(args[0]);
        var callerPath = Path.GetFullPath(args[1]);
        var before = SHA256.HashData(File.ReadAllBytes(callerPath));
        using var context = new ProductContext(runtime);
        var facade = context.LoadFromAssemblyPath(Path.Combine(runtime, "WindowsBase.dll"));
        var caller = context.LoadFromAssemblyPath(callerPath).GetType("RPF.Validation.DispatcherYieldParityV865.YieldCaller", true)!;
        var dispatcher = facade.GetType("System.Windows.Threading.Dispatcher", true)!;
        Require(dispatcher.Assembly.GetName().Name == "RPF.WindowsBase");
        var capture = caller.GetMethod("Capture")!;
        Require(capture.ReturnType.Assembly.GetName().Name == "RPF.WindowsBase");
        Require(capture.ReturnType.FullName == "System.Windows.Threading.DispatcherPriorityAwaitable");
        _ = dispatcher.GetProperty("CurrentDispatcher")!.GetValue(null);
        var instance = dispatcher.GetProperty("CurrentDispatcher")!.GetValue(null)!;
        var called = false;
        var task = (Task)caller.GetMethod("Await")!.Invoke(null, [(Action)(() => called = true)])!;
        Require(!task.IsCompleted && !called);
        var awaitable = capture.Invoke(null, null)!;
        var queued = false;
        Require(!(bool)caller.GetMethod("Queue")!.Invoke(null, [awaitable, (Action)(() => queued = true)])!);
        dispatcher.GetMethod("Pump")!.Invoke(instance, null);
        Require(task.IsCompletedSuccessfully && called && queued);
        Require(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(callerPath))));
        return 0;
    }

    /// <summary>Requires an observed binary compatibility property.</summary>
    /// <param name="condition">The property.</param>
    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Genuine caller compatibility failed.");
        }
    }

    /// <summary>Resolves only explicitly supplied product assemblies.</summary>
    /// <param name="directory">The isolated runtime directory.</param>
    private sealed class ProductContext(string directory) : AssemblyLoadContext(isCollectible: true), IDisposable
    {
        /// <summary>Resolves the product assembly without host fallback.</summary>
        /// <param name="assemblyName">The requested assembly.</param>
        /// <returns>The isolated assembly or a platform fallback.</returns>
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var path = Path.Combine(directory, assemblyName.Name + ".dll");
            if (File.Exists(path))
            {
                return LoadFromAssemblyPath(path);
            }

            if (assemblyName.Name is "WindowsBase" or "RPF.WindowsBase")
            {
                throw new FileNotFoundException("Required isolated facade or implementation missing.", path);
            }

            return null;
        }

        /// <summary>Releases the collectible context.</summary>
        public void Dispose() => Unload();
    }
}

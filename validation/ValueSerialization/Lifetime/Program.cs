// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

internal static class Program
{
    private static int Main(string[] args)
    {
        var target = Path.GetFullPath(Path.Combine(args[0], "System.Xaml.dll"));
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(target);
        try
        {
            var observations = Probe.Run(Path.GetFullPath(args[1]));
            Console.WriteLine(JsonSerializer.Serialize(new { target, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(target))), fullName = assembly.FullName, observations }));
            return 0;
        }
        catch (Exception error)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { target, error = error.GetType().FullName, error.Message }));
            return 1;
        }
    }
}

internal static class Probe
{
    private static object? _heldSerializer;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static object Run(string pluginPath)
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        WeakReference[]? weak = null;
        Exception? failure = null;
        var threadId = 0;
        var thread = new Thread(() =>
        {
            try
            {
                threadId = Environment.CurrentManagedThreadId;
                weak = Create(pluginPath, hold: true);
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                ready.Set();
            }

            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                failure = new TimeoutException("The lifetime observer did not release its worker.");
            }
        }) { IsBackground = true };
        thread.Start();
        object result;
        var joined = false;
        try
        {
            if (!ready.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException("The lifetime observer worker did not finish setup.");
            }

            if (failure is not null)
            {
                throw failure;
            }

            var references = weak ?? throw new InvalidOperationException("The collectible exercise did not run.");
            Collect();
            var rooted = references.All(static item => item.IsAlive);
            if (!rooted)
            {
                throw new InvalidOperationException("The intentionally held serializer must keep its own plugin types alive.");
            }

            ClearHeld();
            Collect();
            var released = references.All(static item => !item.IsAlive);
            var instancesReleased = !references[2].IsAlive && !references[3].IsAlive;
            if (!instancesReleased)
            {
                throw new InvalidOperationException("Released serializer instances remained rooted on a still-live idle physical thread: " + string.Join(',', references.Select(static item => item.IsAlive)));
            }

            result = new { pluginTypeAndNamedRoundtrip = true, converterRoundtrip = true, unresolvedNameThrows = true, heldSerializersRootPlugin = rooted,
                serializerAndAdapterReleasedOnLiveIdleThread = instancesReleased, allPluginReferencesReleased = released, finalAlive = references.Select(static item => item.IsAlive).ToArray(),
                unloadCompatibilityVerified = false, threadId, threadAlive = thread.IsAlive };
        }
        finally
        {
            ClearHeld();
            release.Set();
            joined = thread.Join(TimeSpan.FromSeconds(10));
        }

        if (!joined)
        {
            throw new TimeoutException("The lifetime observer worker did not finish.");
        }

        return result;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] Create(string pluginPath, bool hold)
    {
        var context = new PluginContext();
        var assembly = context.LoadFromAssemblyPath(pluginPath);
        using (context.EnterContextualReflection())
        {
            var type = assembly.GetType("ValueSerializerPlugin.PluginValue", throwOnError: true) ?? throw new InvalidOperationException();
            var named = assembly.GetType("ValueSerializerPlugin.NamedValue", throwOnError: true) ?? throw new InvalidOperationException();
            var unresolved = assembly.GetType("ValueSerializerPlugin.UnresolvedValue", throwOnError: true) ?? throw new InvalidOperationException();
            var converted = assembly.GetType("ValueSerializerPlugin.ConvertedValue", throwOnError: true) ?? throw new InvalidOperationException();
            var serializer = ValueSerializer.GetSerializerFor(type) ?? throw new InvalidOperationException("Missing type-form plugin serializer.");
            var namedSerializer = ValueSerializer.GetSerializerFor(named) ?? throw new InvalidOperationException("Missing named plugin serializer.");
            var adapter = ValueSerializer.GetSerializerFor(converted) ?? throw new InvalidOperationException("Missing plugin converter adapter.");
            var value = serializer.ConvertFromString("37", null);
            if (serializer.ConvertToString(value, null) != "37" || namedSerializer.ConvertToString(value, null) != "37" || serializer.GetType().Assembly != assembly ||
                adapter.ConvertToString(adapter.ConvertFromString("37", null), null) != "37")
            {
                throw new InvalidOperationException("The plugin did not use its own actual serializer and value.");
            }

            try
            {
                _ = ValueSerializer.GetSerializerFor(unresolved);
                throw new InvalidOperationException("An unresolved nonempty name incorrectly suppressed discovery.");
            }
            catch (TypeLoadException)
            {
            }

            if (hold)
            {
                _heldSerializer = new object[] { serializer, adapter };
            }

            var weak = new[] { new WeakReference(context), new WeakReference(type), new WeakReference(serializer), new WeakReference(adapter) };
            context.Unload();
            return weak;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ClearHeld() => _heldSerializer = null;

    private static void Collect()
    {
        for (var attempt = 0; attempt < 12; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    private sealed class PluginContext() : AssemblyLoadContext(isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName) => assemblyName.Name == "System.Xaml" ? typeof(ValueSerializer).Assembly : null;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;
using RPF.Presentation;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures an unchanged GTK timer tick on the thread that owns the palette.</summary>
public class GtkIdlePaletteBenchmarks
{
    /// <summary>The delegate to the production timer callback.</summary>
    private Action<object?, EventArgs>? _tick;

    /// <summary>Stops the palette's GTK timer on the same thread that created it.</summary>
    private Action? _dispose;

    /// <summary>Installs GTK and resolves the callbacks outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const BindingFlags StaticInternal = BindingFlags.Static | BindingFlags.NonPublic;
        const BindingFlags InstanceInternal = BindingFlags.Instance | BindingFlags.NonPublic;
        var palette = typeof(LinuxSystemColors);
        var dialog = palette.Assembly.GetType("Microsoft.Win32.GtkFileDialog", throwOnError: true)!;
        dialog.GetMethod("InitializeSystemColors", StaticInternal)!.CreateDelegate<Action>()();
        var sourceType = palette.GetNestedType("GtkSystemColorSource", BindingFlags.NonPublic)!;
        var source = Activator.CreateInstance(sourceType, InstanceInternal, binder: null, [Dispatcher.CurrentDispatcher], culture: null);
        _tick = sourceType.GetMethod("OnTick", InstanceInternal)!.CreateDelegate<Action<object?, EventArgs>>(source);
        _dispose = sourceType.GetMethod("DisposeNative", InstanceInternal)!.CreateDelegate<Action>(source);
    }

    /// <summary>Stops the palette timer and releases native subscriptions.</summary>
    [GlobalCleanup]
    public void Cleanup() => _dispose?.Invoke();

    /// <summary>Pumps one unchanged timer tick without changing the GTK theme.</summary>
    [Benchmark]
    public void PumpIdlePalette() => _tick!(null, EventArgs.Empty);
}

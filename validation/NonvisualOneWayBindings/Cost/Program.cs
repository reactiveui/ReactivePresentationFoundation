// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;

namespace NonvisualBindingCost;

/// <summary>Measures unchanged public unbound operations and an existing visual binding control.</summary>
public static class Probe
{
    /// <summary>The independently escaped results.</summary>
    private static object?[]? _retained;

    /// <summary>The ordinary writable local property.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register("BindingCostValue", typeof(int), typeof(DependencyObject), new PropertyMetadata(0));

    /// <summary>The shared validated value avoids unrelated integer boxing.</summary>
    private static readonly object First = 1;

    /// <summary>The shared current assignment avoids unrelated integer boxing.</summary>
    private static readonly object Second = 2;

    /// <summary>Measures the chosen operation after warming the same actual target and path.</summary>
    /// <returns>The successful observer marker after retained-result checks.</returns>
    public static int Measure()
    {
        const int warmup = 128;
        const int samples = 512;
        var mode = Environment.GetEnvironmentVariable("RPF_BINDING_COST_MODE") ?? throw new InvalidOperationException("Require mode.");
        var output = Environment.GetEnvironmentVariable("RPF_BINDING_COST_OUTPUT") ?? throw new InvalidOperationException("Require output.");
        var target = new DependencyObject();
        target.SetValue(ValueProperty, First);
        for (var i = 0; i < warmup; i++)
        {
            _ = Operation(mode, target);
        }

        var retained = new object?[samples];
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < samples; i++)
        {
            retained[i] = Operation(mode, target);
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        _retained = retained;
        using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(file, new { mode, warmup, samples, bytes, bytesPerOperation = bytes / (double)samples,
            retained = _retained.Length, thread = Environment.CurrentManagedThreadId, corelib = typeof(object).Assembly.Location });
        return retained.Length == samples && (mode != "positive" || bytes >= samples * 4096L) ? 31 : 0;
    }

    /// <summary>Performs one independently selected canonical public operation.</summary>
    /// <param name="mode">The frozen operation identity.</param>
    /// <param name="target">The warmed ordinary target.</param>
    /// <returns>The result retained beyond the measurement.</returns>
    private static object? Operation(string mode, DependencyObject target)
    {
        switch (mode)
        {
            case "ctor-do": return new DependencyObject();
            case "ctor-fce": return new FrameworkContentElement();
            case "read": return target.GetValue(ValueProperty);
            case "read-local": return target.ReadLocalValue(ValueProperty);
            case "write-clear": target.SetValue(ValueProperty, First); target.ClearValue(ValueProperty); return target.GetValue(ValueProperty);
            case "current": target.SetCurrentValue(ValueProperty, Second); return target.GetValue(ValueProperty);
            case "fe-binding":
                var element = new FrameworkElement();
                _ = BindingOperations.SetBinding(element, ValueProperty, new Binding(nameof(Source.Value)) { Source = new Source(), Mode = BindingMode.OneTime });
                if (!Equals(element.GetValue(ValueProperty), 1)) { throw new InvalidOperationException("Visual binding control failed."); }
                return element;
            case "positive": return new byte[4096];
            default: throw new ArgumentException("Unknown mode.", nameof(mode));
        }
    }

    /// <summary>The actual readable explicit source for the visual control.</summary>
    private sealed class Source
    {
        /// <summary>Gets the fixed initial value.</summary>
        public int Value => 1;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.Bindings.Benchmarks;

/// <summary>Finds an ancestor of an element inside the content of a visual brush, which continues through the inheritance context after the last parent.</summary>
[MemoryDiagnoser]
public class FindAncestorBrushBenchmarks
{
    /// <summary>The name of the element that owns the brush.</summary>
    private const string HostName = "BrushHost";

    /// <summary>The element that is searched for ancestors, at the bottom of the brush content.</summary>
    private Border? _target;

    /// <summary>The element that owns the brush.</summary>
    private Grid? _host;

    /// <summary>The brush whose content holds the target.</summary>
    private VisualBrush? _brush;

    /// <summary>The binding that finds the host by its type.</summary>
    private Binding? _binding;

    /// <summary>Gets or sets the number of elements of the brush content that lie between the target and the brush.</summary>
    [Params(1, 8, 32)]
    public int Depth { get; set; }

    /// <summary>Creates the brush content and the host, and checks that the search reaches the host.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _target = new();
        var top = _target;
        for (var level = 1; level < Depth; level++)
        {
            top = new Border { Child = top };
        }

        _brush = new VisualBrush { Visual = top };
        _host = new() { Name = HostName, Tag = _brush };
        _binding = new(nameof(FrameworkElement.Name)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Grid), 1) };
        _ = _target.SetBinding(FrameworkElement.TagProperty, _binding);
        if (!Equals(_target.Tag, HostName))
        {
            throw new InvalidOperationException("The ancestor search did not reach the owner of the brush.");
        }
    }

    /// <summary>Attaches the binding to the element again, which resolves the ancestor through the brush from the start.</summary>
    /// <returns>The name of the ancestor that the binding found.</returns>
    [Benchmark]
    public object? SetBindingThroughBrush()
    {
        _ = _target!.SetBinding(FrameworkElement.TagProperty, _binding!);
        return _target.Tag;
    }

    /// <summary>Takes the brush away from its owner and gives it back, so that the binding loses its ancestor and resolves it again.</summary>
    /// <returns>The name of the ancestor that the binding found.</returns>
    [Benchmark]
    public object? ReresolveWhenBrushReturns()
    {
        _host!.Tag = null;
        _host.Tag = _brush;
        return _target!.Tag;
    }
}

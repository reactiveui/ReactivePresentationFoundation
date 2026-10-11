// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures property propagation and implicit styling of an attached flow document.</summary>
public class DocumentInheritanceBenchmarks
{
    /// <summary>The first document and its resource scope.</summary>
    private FlowDocument? _first;

    /// <summary>The second document with a different implicit paragraph style.</summary>
    private FlowDocument? _second;

    /// <summary>The section moved between resource scopes.</summary>
    private Section? _section;

    /// <summary>The last paragraph in the section.</summary>
    private Paragraph? _tail;

    /// <summary>The last text leaf in the section.</summary>
    private Run? _leaf;

    /// <summary>Alternates between distinct accepted values or owners.</summary>
    private bool _switch;

    /// <summary>Gets or sets the number of paragraphs affected by each operation.</summary>
    [Params(8, 48)]
    public int Paragraphs { get; set; }

    /// <summary>Creates two real resource scopes and attaches the benchmark section.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _first = CreateDocument("first");
        _second = CreateDocument("second");
        _section = new();
        for (var index = 0; index < Paragraphs; index++)
        {
            _leaf = new("Pump operating normally");
            _tail = new(_leaf);
            _section.Blocks.Add(_tail);
        }

        _first.Blocks.Add(_section);
        _ = _leaf!.DataContext;
        _ = _tail!.Tag;
    }

    /// <summary>Publishes an inherited context through the document and reads its last leaf.</summary>
    /// <returns>The effective context at the leaf.</returns>
    [Benchmark]
    public object? PublishInheritedContext()
    {
        _switch = !_switch;
        _first!.DataContext = _switch ? "active" : "standby";
        return _leaf!.DataContext;
    }

    /// <summary>Moves formatted content between resource scopes and reads its implicit style.</summary>
    /// <returns>The style's effective tag.</returns>
    [Benchmark]
    public object? MoveStyledSection()
    {
        _switch = !_switch;
        var (source, destination) = _switch ? (_first!, _second!) : (_second!, _first!);
        _ = source.Blocks.Remove(_section!);
        destination.Blocks.Add(_section!);
        return _tail!.Tag;
    }

    /// <summary>Creates a scope that supplies an implicit paragraph style.</summary>
    /// <param name="tag">The effective setter value.</param>
    /// <returns>The configured resource scope.</returns>
    private static FlowDocument CreateDocument(string tag)
    {
        var document = new FlowDocument();
        var style = new Style(typeof(Paragraph));
        style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, tag));
        document.Resources[typeof(Paragraph)] = style;
        return document;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures local font assignment and desktop default restoration on inline content.</summary>
public class SystemFontCoercionBenchmarks
{
    /// <summary>The registered metadata size.</summary>
    private const double DefaultSize = 12;

    /// <summary>The inline content receiving the inherited value.</summary>
    private readonly Run _run = new("RPF");

    /// <summary>Editor whose implicit document reads the host default.</summary>
    private readonly RichTextBox _implicitEditor = new();

    /// <summary>The root that receives explicit formatting.</summary>
    private TextBlock _block = null!;

    /// <summary>The editor with a collapsed selection.</summary>
    private RichTextBox _editor = null!;

    /// <summary>Gets or sets the local size, equal to or distinct from the metadata default.</summary>
    [Params(DefaultSize, 18.0)]
    public double Size { get; set; }

    /// <summary>Attaches the inline before measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _block = new(_run);
        _editor = new(new FlowDocument(new Paragraph(new Run("Text")))) { FontSize = Size };
    }

    /// <summary>Moves the caret to clear pending formatting and steps the typing size twice.</summary>
    [Benchmark]
    public void StepTypingSize()
    {
        var start = _editor.Document.ContentStart;
        _editor.SelectAll();
        _editor.Selection.Select(start, start);
        EditingCommands.IncreaseFontSize.Execute(null, _editor);
        EditingCommands.DecreaseFontSize.Execute(null, _editor);
    }

    /// <summary>Reads both default and explicitly sized document hosts.</summary>
    /// <returns>The two document font sizes.</returns>
    [Benchmark]
    public double ReadDocumentSizes() => _implicitEditor.Document.FontSize + _editor.Document.FontSize;

    /// <summary>Sets and clears a local font size and reads both inherited results.</summary>
    /// <returns>The sum of the explicit and restored sizes.</returns>
    [Benchmark]
    public double AssignAndRestore()
    {
        _block.FontSize = Size;
        var local = _run.FontSize;
        _block.ClearValue(TextBlock.FontSizeProperty);
        return local + _run.FontSize;
    }
}

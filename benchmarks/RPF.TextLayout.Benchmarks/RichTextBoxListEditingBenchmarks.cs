// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the list commands of a rich text box over a document with many paragraphs or list items: toggling bullets, changing the marker style, and indenting.</summary>
public class RichTextBoxListEditingBenchmarks
{
    /// <summary>Width of the layout workload.</summary>
    private const int LayoutWidth = 640;

    /// <summary>Height of the layout workload.</summary>
    private const int LayoutHeight = 480;

    /// <summary>The editor that holds the paragraphs.</summary>
    private RichTextBox _plain = new();

    /// <summary>The editor that holds one list with an item for each paragraph.</summary>
    private RichTextBox _listed = new();

    /// <summary>Gets or sets the number of paragraphs or list items.</summary>
    [Params(100, 1000)]
    public int Items { get; set; }

    /// <summary>Builds an editor of plain paragraphs and an editor of one list, with deterministic character measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        _plain = CreateEditor();
        _listed = CreateEditor();
        _listed.SelectAll();
        EditingCommands.ToggleBullets.Execute(null, _listed);
    }

    /// <summary>Measures default indentation and marker placement when a list is relaid out.</summary>
    /// <returns>The measured content width.</returns>
    [Benchmark]
    public double LayoutSymbolMarkers()
    {
        _listed.InvalidateMeasure();
        _listed.Measure(new(LayoutWidth, LayoutHeight));
        _listed.Arrange(new(0, 0, LayoutWidth, LayoutHeight));
        return _listed.ExtentWidth;
    }

    /// <summary>Turns every paragraph into a list item and back into a paragraph.</summary>
    /// <returns>The number of top level blocks, which is the paragraph count again.</returns>
    [Benchmark]
    public int ToggleBulletsOnAndOff()
    {
        _plain.SelectAll();
        EditingCommands.ToggleBullets.Execute(null, _plain);
        EditingCommands.ToggleBullets.Execute(null, _plain);
        return _plain.Document.Blocks.Count;
    }

    /// <summary>Changes the marker style of the list of every item from bullets to numbers and back.</summary>
    /// <returns>The number of top level blocks, which is one.</returns>
    [Benchmark]
    public int SwitchMarkerStyle()
    {
        _listed.SelectAll();
        EditingCommands.ToggleNumbering.Execute(null, _listed);
        EditingCommands.ToggleBullets.Execute(null, _listed);
        return _listed.Document.Blocks.Count;
    }

    /// <summary>Indents every item of the list by one level and takes the level away again.</summary>
    /// <returns>The number of top level blocks, which is one.</returns>
    [Benchmark]
    public int IndentAndOutdent()
    {
        _listed.SelectAll();
        EditingCommands.IncreaseIndentation.Execute(null, _listed);
        EditingCommands.DecreaseIndentation.Execute(null, _listed);
        return _listed.Document.Blocks.Count;
    }

    /// <summary>Creates an editor with a paragraph for each item.</summary>
    /// <returns>The editor.</returns>
    private RichTextBox CreateEditor()
    {
        var box = new RichTextBox { AcceptsTab = true, IsUndoEnabled = false };
        box.Document.Blocks.Clear();
        for (var index = 0; index < Items; index++)
        {
            box.Document.Blocks.Add(new Paragraph(new Run("Pump operating normally")));
        }

        return box;
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    internal sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}

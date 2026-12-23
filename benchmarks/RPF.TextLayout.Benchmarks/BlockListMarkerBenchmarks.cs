// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures list markers anchored to embedded block elements.</summary>
public class BlockListMarkerBenchmarks
{
    /// <summary>Width of the editor in device independent pixels.</summary>
    private const int Width = 640;

    /// <summary>Height of the editor in device independent pixels.</summary>
    private const int Height = 480;

    /// <summary>The existing document to reflow.</summary>
    private readonly RichTextBox _editor = new();

    /// <summary>The next layout width.</summary>
    private int _width = Width;

    /// <summary>Gets or sets the number of embedded elements.</summary>
    [Params(10, 100)]
    public int Items { get; set; }

    /// <summary>Gets or sets whether embedded children share a paragraph with text.</summary>
    [Params(false, true)]
    public bool Inline { get; set; }

    /// <summary>Gets or sets whether to constrain inline objects to a fixed line height.</summary>
    [Params(false, true)]
    public bool FixedHeight { get; set; }

    /// <summary>Creates numbered blocks of varying heights.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new RichTextBoxListEditingBenchmarks.CharacterMeasurer();
        const int MinimumHeight = 12;
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal };
        if (FixedHeight)
        {
            const int LineHeight = 24;
            list.LineHeight = LineHeight;
            list.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        }

        for (var index = 0; index < Items; index++)
        {
            var item = new ListItem();
            var child = new Border { Width = MinimumHeight, Height = MinimumHeight + index };
            if (Inline)
            {
                var paragraph = new Paragraph(new InlineUIContainer(child));
                paragraph.Inlines.Add(new Run("inline"));
                item.Blocks.Add(paragraph);
            }
            else
            {
                item.Blocks.Add(new BlockUIContainer(child));
            }

            list.ListItems.Add(item);
        }

        _editor.Document.Blocks.Clear();
        _editor.Document.Blocks.Add(list);
        _ = _editor.ApplyTemplate();
        if (_editor.Template is null)
        {
            throw new InvalidOperationException("The editor template is required for layout.");
        }
    }

    /// <summary>Changes the viewport width so cached layout cannot satisfy the request.</summary>
    /// <returns>The new extent.</returns>
    [Benchmark]
    public double ReflowBlocks()
    {
        _width = _width == Width ? Width + 1 : Width;
        _editor.Measure(new(_width, Height));
        _editor.Arrange(new(0, 0, _width, Height));
        return _editor.ExtentHeight;
    }
}

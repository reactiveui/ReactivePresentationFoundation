// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures full pointer caret assignment at embedded block boundaries.</summary>
public class RichTextBoxBlockCaretBenchmarks
{
    /// <summary>The editor under measurement.</summary>
    private RichTextBox _box = null!;

    /// <summary>The symbol position after the object.</summary>
    private TextPointer _afterObject = null!;

    /// <summary>The symbol position in the following block.</summary>
    private TextPointer _nextBlock = null!;

    /// <summary>Gets or sets the number of preceding paragraphs.</summary>
    [Params(1, 100)]
    public int Paragraphs { get; set; }

    /// <summary>Creates the representative document outside timing.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _box = new();
        _box.Document.Blocks.Clear();
        for (var index = 0; index < Paragraphs; index++)
        {
            _box.Document.Blocks.Add(new Paragraph(new Run("preceding text")));
        }

        var container = new BlockUIContainer(new Button());
        var following = new Paragraph(new Run("following text"));
        _box.Document.Blocks.Add(container);
        _box.Document.Blocks.Add(following);
        _afterObject = container.ContentEnd;
        _nextBlock = following.ContentStart;
    }

    /// <summary>Assigns both symbol positions through the public entry point.</summary>
    /// <returns>The final caret position.</returns>
    [Benchmark]
    public TextPointer AssignBothPositions()
    {
        _box.CaretPosition = _afterObject;
        _box.CaretPosition = _nextBlock;
        return _box.CaretPosition;
    }

    /// <summary>Moves across the two distinct caret stops in each direction.</summary>
    /// <returns>The final caret position.</returns>
    [Benchmark]
    public TextPointer MoveAcrossBoundary()
    {
        _box.CaretPosition = _afterObject;
        EditingCommands.MoveRightByCharacter.Execute(null, _box);
        EditingCommands.MoveLeftByCharacter.Execute(null, _box);
        return _box.CaretPosition;
    }
}

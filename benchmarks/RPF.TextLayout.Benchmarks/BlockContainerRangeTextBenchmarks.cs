// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures reading the plain text of a document range that holds block containers.</summary>
public class BlockContainerRangeTextBenchmarks
{
    /// <summary>The number of paragraphs of the document.</summary>
    private const int ParagraphCount = 64;

    /// <summary>The range of the whole document.</summary>
    private TextRange? _range;

    /// <summary>Gets or sets the number of block containers between the paragraphs.</summary>
    [Params(0, 8, 64)]
    public int Containers { get; set; }

    /// <summary>Builds a document of paragraphs with a block container after the first paragraphs.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var document = new FlowDocument();
        for (var index = 0; index < ParagraphCount; index++)
        {
            document.Blocks.Add(new Paragraph(new Run("Pump operating normally")));
            if (index < Containers)
            {
                document.Blocks.Add(new BlockUIContainer(new Border()));
            }
        }

        _range = new(document.ContentStart, document.ContentEnd);
        _ = _range.Text;
    }

    /// <summary>Reads the text of the whole document.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int ReadDocumentText() => _range!.Text.Length;
}

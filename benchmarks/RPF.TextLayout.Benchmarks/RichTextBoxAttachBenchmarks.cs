// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures giving a rich text box a flow document, which refreshes the inherited values of every element of the document.</summary>
public class RichTextBoxAttachBenchmarks
{
    /// <summary>The number of documents that an operation attaches.</summary>
    private const int Operations = 4;

    /// <summary>The documents that the operation attaches.</summary>
    private FlowDocument[] _documents = [];

    /// <summary>The editor that the documents are attached to.</summary>
    private RichTextBox _box = new();

    /// <summary>Gets or sets the number of paragraphs.</summary>
    [Params(100, 400)]
    public int Paragraphs { get; set; }

    /// <summary>Installs deterministic character measurement.</summary>
    [GlobalSetup]
    public void Setup() => TextServices.Measurer = new CharacterMeasurer();

    /// <summary>Builds documents and an editor, because a document belongs to one editor at a time.</summary>
    [IterationSetup]
    public void CreateDocuments()
    {
        _box = new();
        _documents = new FlowDocument[Operations];
        for (var document = 0; document < Operations; document++)
        {
            _documents[document] = new();
            for (var index = 0; index < Paragraphs; index++)
            {
                var paragraph = new Paragraph(new Run("Pump operating normally"));
                paragraph.Inlines.Add(new Bold(new Run(" and bold")));
                _documents[document].Blocks.Add(paragraph);
            }
        }
    }

    /// <summary>Gives the editor the documents one after the other.</summary>
    /// <returns>The number of blocks of the last document.</returns>
    [Benchmark]
    public int Attach()
    {
        for (var index = 0; index < Operations; index++)
        {
            _box.Document = _documents[index];
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}

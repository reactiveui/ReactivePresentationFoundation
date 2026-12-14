// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures an edit of a flow document followed by the pagination, while a viewer listens to <c>PagesChanged</c>, so that the pages the edit changed are found.</summary>
public class FlowPagesChangedBenchmarks
{
    /// <summary>The number of characters of a paragraph.</summary>
    private const int ParagraphLength = 190;

    /// <summary>The font size of the document.</summary>
    private const double TextSize = 10;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The binding flags that find the setting of the delay by name, whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The words that fill a paragraph.</summary>
    private const string Filler = "lorem ipsum ";

    /// <summary>The divisor that gives the middle of the document.</summary>
    private const int Halves = 2;

    /// <summary>The divisor that gives the tenth of the document at its end.</summary>
    private const int Tenths = 10;

    /// <summary>The paginator of the document.</summary>
    private DocumentPaginator _paginator = null!;

    /// <summary>The run that the middle edit changes.</summary>
    private Run _middle = new();

    /// <summary>The run near the end that the late edit changes.</summary>
    private Run _late = new();

    /// <summary>The texts that an edit alternates between, which have the same length.</summary>
    private string[] _texts = [];

    /// <summary>The counter that makes every edit a change.</summary>
    private int _edits;

    /// <summary>The sum of the counts of the events.</summary>
    private long _reported;

    /// <summary>The frame that a background repagination ends when its event arrives, or null when none waits.</summary>
    private DispatcherFrame? _waiting;

    /// <summary>Gets or sets the number of paragraphs of the document.</summary>
    [Params(100, 500)]
    public int Paragraphs { get; set; }

    /// <summary>Creates the document, installs the measurement service and subscribes to the event.</summary>
    [GlobalSetup(Targets = [nameof(EditMiddleAndPaginate), nameof(EditNearTheEndAndPaginate)])]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        var document = new FlowDocument { FontSize = TextSize, ColumnWidth = PageWidth * Halves };
        for (var index = 0; index < Paragraphs; index++)
        {
            var text = new StringBuilder(ParagraphLength + Filler.Length);
            _ = text.Append(CultureInfo.InvariantCulture, $"Paragraph {index} ");
            while (text.Length < ParagraphLength)
            {
                _ = text.Append(Filler);
            }

            var run = new Run(text.ToString(0, ParagraphLength));
            document.Blocks.Add(new Paragraph(run));
            if (index == Paragraphs / Halves)
            {
                _middle = run;
            }

            if (index == Paragraphs - (Paragraphs / Tenths))
            {
                _late = run;
            }
        }

        _texts = [new('a', ParagraphLength), new('b', ParagraphLength)];
        _paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        _paginator.PageSize = new(PageWidth, PageHeight);
        _paginator.PagesChanged += OnPagesChanged;
        _paginator.ComputePageCount();
    }

    /// <summary>Creates the document as <see cref="Setup"/> does and starts the background repagination at once, so that the drain does not measure the wait for the edits to stop.</summary>
    [GlobalSetup(Target = nameof(EditMiddleAndDrainBackground))]
    public void SetupWithoutWait()
    {
        Setup();
        _paginator.GetType().GetProperty("RefreshDelay", AnyMember)?.SetValue(_paginator, TimeSpan.Zero);
    }

    /// <summary>Changes one paragraph in the middle without changing its length and paginates again.</summary>
    /// <returns>The sum of the counts of the events so far.</returns>
    [Benchmark]
    public long EditMiddleAndPaginate()
    {
        _edits++;
        _middle.Text = _texts[_edits & 1];
        _ = _paginator.PageCount;
        return _reported;
    }

    /// <summary>Changes a paragraph at nine tenths of the document without changing its length and paginates again.</summary>
    /// <returns>The sum of the counts of the events so far.</returns>
    [Benchmark]
    public long EditNearTheEndAndPaginate()
    {
        _edits++;
        _late.Text = _texts[_edits & 1];
        _ = _paginator.PageCount;
        return _reported;
    }

    /// <summary>Changes one paragraph in the middle without changing its length and lets the dispatcher run the repagination in the background until the event of the changed pages arrives.</summary>
    /// <returns>The sum of the counts of the events so far.</returns>
    [Benchmark]
    public long EditMiddleAndDrainBackground()
    {
        _edits++;
        _middle.Text = _texts[_edits & 1];
        var frame = new DispatcherFrame();
        _waiting = frame;
        Dispatcher.PushFrame(frame);
        _waiting = null;
        return _reported;
    }

    /// <summary>Adds up the page counts of the events (a count to the end is int.MaxValue), without paginating inside the handler.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The changed range.</param>
    private void OnPagesChanged(object sender, PagesChangedEventArgs e)
    {
        _reported += e.Count;
        _waiting?.Continue = false;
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

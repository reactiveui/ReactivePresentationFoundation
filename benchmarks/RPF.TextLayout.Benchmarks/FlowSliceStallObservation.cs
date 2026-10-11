// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Observes how long the dispatcher is kept from other background work while the repagination that follows an edit runs behind a <c>PagesChanged</c> handler:
/// a chain of background operations records the time between two of its runs, and the longest gap is the longest stall.
/// </summary>
internal sealed class FlowSliceStallObservation
{
    /// <summary>The number of characters of a paragraph.</summary>
    private const int ParagraphLength = 190;

    /// <summary>The font size of the document.</summary>
    private const double TextSize = 10;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The words that fill a paragraph.</summary>
    private const string Filler = "lorem ipsum ";

    /// <summary>The divisor that gives the middle of the document.</summary>
    private const int Halves = 2;

    /// <summary>The number of milliseconds in a second, which turns clock ticks into milliseconds.</summary>
    private const double MillisecondsPerSecond = 1000.0;

    /// <summary>The number of repetitions that are run before the measured ones.</summary>
    private const int Warmups = 2;

    /// <summary>The paginator of the document.</summary>
    private readonly DocumentPaginator _paginator;

    /// <summary>The run that an edit changes.</summary>
    private readonly Run _middle = new();

    /// <summary>The frame that the event ends.</summary>
    private DispatcherFrame _frame = new();

    /// <summary>The clock reading of the previous run of the chain, or zero before the first.</summary>
    private long _previous;

    /// <summary>The longest gap in clock ticks between two runs of the chain in this repetition.</summary>
    private long _longest;

    /// <summary>The number of runs of the chain in this repetition.</summary>
    private int _beats;

    /// <summary>Initializes a new instance of the <see cref="FlowSliceStallObservation"/> class.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    private FlowSliceStallObservation(int paragraphs)
    {
        TextServices.Measurer = new CharacterMeasurer();
        var document = new FlowDocument { FontSize = TextSize, ColumnWidth = PageWidth * Halves };
        for (var index = 0; index < paragraphs; index++)
        {
            var text = new StringBuilder(ParagraphLength + Filler.Length);
            _ = text.Append(CultureInfo.InvariantCulture, $"Paragraph {index} ");
            while (text.Length < ParagraphLength)
            {
                _ = text.Append(Filler);
            }

            var run = new Run(text.ToString(0, ParagraphLength));
            document.Blocks.Add(new Paragraph(run));
            if (index == paragraphs / Halves)
            {
                _middle = run;
            }
        }

        _paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        _paginator.PageSize = new(PageWidth, PageHeight);
        _paginator.PagesChanged += OnPagesChanged;
        _paginator.ComputePageCount();
    }

    /// <summary>Gets or sets the time of the last repetition from the edit to the event, in milliseconds.</summary>
    private double TotalMilliseconds { get; set; }

    /// <summary>Runs the observation and writes one line for each repetition.</summary>
    /// <param name="paragraphs">The number of paragraphs of the document.</param>
    /// <param name="repeat">The number of measured repetitions.</param>
    /// <param name="output">Where the lines go.</param>
    internal static void Run(int paragraphs, int repeat, TextWriter output)
    {
        var observation = new FlowSliceStallObservation(paragraphs);
        output.WriteLine("paragraphs,repetition,total-ms,longest-gap-ms,chain-runs");
        for (var round = -Warmups; round < repeat; round++)
        {
            observation.Edit(round);
            if (round >= 0)
            {
                output.WriteLine(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{paragraphs},{round},{observation.TotalMilliseconds:F2},{observation._longest * MillisecondsPerSecond / Stopwatch.Frequency:F2},{observation._beats}"));
            }
        }
    }

    /// <summary>Changes a paragraph and lets the dispatcher run until the event of the changed pages arrives.</summary>
    /// <param name="round">The number of the repetition, which makes every edit a change.</param>
    private void Edit(int round)
    {
        _previous = 0;
        _longest = 0;
        _beats = 0;
        _frame = new();
        var start = Stopwatch.GetTimestamp();
        _middle.Text = new((round & 1) == 0 ? 'a' : 'b', ParagraphLength);
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Beat, DispatcherPriority.Background);
        Dispatcher.PushFrame(_frame);
        TotalMilliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    /// <summary>Records the time since the previous run of the chain and queues the next one.</summary>
    private void Beat()
    {
        var now = Stopwatch.GetTimestamp();
        if (_previous != 0)
        {
            _longest = Math.Max(_longest, now - _previous);
        }

        _previous = now;
        _beats++;
        if (_frame.Continue)
        {
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(Beat, DispatcherPriority.Background);
        }
    }

    /// <summary>Ends the wait when the pages that the edit changed are reported.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The changed range.</param>
    private void OnPagesChanged(object sender, PagesChangedEventArgs e) => _frame.Continue = false;

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}

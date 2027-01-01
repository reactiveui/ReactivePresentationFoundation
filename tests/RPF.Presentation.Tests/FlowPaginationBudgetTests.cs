// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the background repagination that follows an edit when a <c>PagesChanged</c> handler listens: every unit of the work is a slice of its own, so the dispatcher
/// is free between them, an edit drops the run that was under way, and a burst of edits starts one run when it is quiet; the pages and the event are those of the synchronous pagination.
/// </summary>
[NotInParallel]
public sealed class FlowPaginationBudgetTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 40;

    /// <summary>The number of lines of a paragraph.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The number of letters that the first lines of the long document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The index of a paragraph in the middle of the long document.</summary>
    private const int Middle = 10;

    /// <summary>The number of seconds after which a wait for the dispatcher gives up.</summary>
    private const int GiveUpSeconds = 30;

    /// <summary>The time that the paginator waits after an edit in the debounce test, which is long against the time the test pumps the dispatcher.</summary>
    private const int QuietMilliseconds = 400;

    /// <summary>The time that the debounce test pumps the dispatcher while the paginator waits.</summary>
    private const int PumpMilliseconds = 80;

    /// <summary>The least number of slices that the repagination of the whole long document takes when a slice lasts no time: one for each block and one for each other unit of work.</summary>
    private const int ManySlices = Paragraphs + 5;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A repagination in slices that last no time gives the event and the columns of the synchronous pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASlicedRepaginationGivesTheEventAndTheColumnsOfTheSynchronousOne()
    {
        var document = Long();
        var paginator = SlicedPaginator(document);
        var changes = new List<PagesChangedEventArgs>();
        var frame = Frame(paginator, changes);

        SetText(document, Middle, Lines(ParagraphLines, 'x'));
        Dispatcher.PushFrame(frame);

        var expected = Synchronous(Middle, Lines(ParagraphLines, 'x'));
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(expected.Changes[0].Start);
        await Assert.That(changes[0].Count).IsEqualTo(expected.Changes[0].Count);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(expected.Columns);
    }

    /// <summary>Changing a nested background affects every band and an interrupted change can be replaced.</summary>
    /// <param name="interrupt">Whether to restore the background and change only the last paragraph.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedBackgroundCanYieldInsideASection(bool interrupt)
    {
        var document = Document();
        var outer = new Section { Background = Brushes.Blue };
        var inner = new Section { Background = Brushes.White };
        for (var index = 0; index < Paragraphs; index++)
        {
            inner.Blocks.Add(LinesParagraph(ParagraphLines));
        }

        outer.Blocks.Add(inner);
        document.Blocks.Add(outer);
        var paginator = SlicedPaginator(document);
        var count = paginator.PageCount;
        var changes = new List<PagesChangedEventArgs>();
        var frame = Frame(paginator, changes);
        var turns = 0;
        inner.Background = Brushes.Red;
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        await Assert.That(count).IsGreaterThan(1);
        await Assert.That(turns).IsGreaterThanOrEqualTo(interrupt ? count + 1 : count + count + Paragraphs);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(interrupt ? count - 1 : 0);
        await Assert.That(changes[0].Count).IsEqualTo(interrupt ? 1 : count);

        void Observe()
        {
            if (!frame.Continue || changes.Count > 0)
            {
                return;
            }

            if (FlowInternals.IsHashingPages(paginator, true))
            {
                turns++;
                if (interrupt && turns > count)
                {
                    inner.Background = Brushes.White;
                    inner.Blocks[Paragraphs - 1].Background = Brushes.Red;
                    return;
                }
            }

            _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
        }
    }

    /// <summary>Interrupting either fingerprint pass or the comparison abandons the incomplete event range.</summary>
    /// <param name="candidate">True for the new layout, false for the published layout and null for the page loop.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    [Arguments(null)]
    public async Task AnEditDuringPageComparisonOnlyReportsTheFinalChange(bool? candidate)
    {
        var document = Long();
        var paginator = SlicedPaginator(document);
        var changes = new List<PagesChangedEventArgs>();
        var frame = Frame(paginator, changes);
        var interrupted = false;
        var premature = false;
        SetText(document, 0, Lines(ParagraphLines, 'x'));
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        var expected = Synchronous(Middle, Lines(ParagraphLines, 'z'));
        await Assert.That(interrupted).IsTrue();
        await Assert.That(premature).IsFalse();
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(expected.Changes[0].Start);
        await Assert.That(changes[0].Count).IsEqualTo(expected.Changes[0].Count);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(expected.Columns);

        void Observe()
        {
            if (!frame.Continue || changes.Count > 0)
            {
                return;
            }

            var ready = candidate is { } pending
                ? FlowInternals.IsHashingPages(paginator, pending)
                : FlowInternals.GetComparisonPage(paginator) == 1;
            if (!ready)
            {
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
                return;
            }

            interrupted = true;
            premature = paginator.IsPageCountValid;
            SetText(document, 0, Lines(ParagraphLines));
            SetText(document, Middle, Lines(ParagraphLines, 'z'));
        }
    }

    /// <summary>An edit while a run is under way starts the repagination over from the new document, and the result is that of the synchronous pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditDuringARunRestartsFromTheNewDocument()
    {
        var document = Long();
        var paginator = SlicedPaginator(document);
        var changes = new List<PagesChangedEventArgs>();
        var frame = Frame(paginator, changes);

        SetText(document, Middle, Lines(ParagraphLines, 'x'));
        FlowInternals.RunBackgroundSlice(paginator);
        SetText(document, Paragraphs - 1, Lines(ParagraphLines, 'y'));
        Dispatcher.PushFrame(frame);

        var twin = Long();
        var twinPaginator = Paginate(twin, HundredWide, FourLinePage);
        _ = twinPaginator.PageCount;
        SetText(twin, Middle, Lines(ParagraphLines, 'x'));
        SetText(twin, Paragraphs - 1, Lines(ParagraphLines, 'y'));
        _ = twinPaginator.PageCount;

        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(twinPaginator));
        await Assert.That(changes.Count).IsGreaterThan(0);
    }

    /// <summary>Each unit of the work of a repagination that lays out every block is a slice of its own when slices last no time: the dispatcher runs other work between the units.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryUnitOfARepaginationIsASliceOfItsOwn()
    {
        var document = Long();
        var paginator = SlicedPaginator(document);
        var changes = new List<PagesChangedEventArgs>();
        var frame = Frame(paginator, changes);
        var beats = 0;
        void Beat()
        {
            beats++;
            if (frame.Continue)
            {
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(Beat, DispatcherPriority.Background);
            }
        }

        // Every block changes, so no block is taken over and every block is laid out again.
        for (var index = 0; index < Paragraphs; index++)
        {
            SetText(document, index, Lines(ParagraphLines, 'x'));
        }

        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Beat, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(beats).IsGreaterThanOrEqualTo(ManySlices);
    }

    /// <summary>An edit releases the run that was under way, so the copy of the document that it laid out is not kept while the next run waits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditReleasesTheRunThatWasUnderWay()
    {
        var document = Long();
        var paginator = SlicedPaginator(document);
        var changes = new List<PagesChangedEventArgs>();
        _ = Frame(paginator, changes);

        SetText(document, Middle, Lines(ParagraphLines, 'x'));
        FlowInternals.RunBackgroundSlice(paginator);
        await Assert.That(FlowInternals.HasRun(paginator)).IsTrue();

        SetText(document, Middle, Lines(ParagraphLines, 'y'));

        await Assert.That(FlowInternals.HasRun(paginator)).IsFalse();
    }

    /// <summary>A burst of edits starts one run, when no edit has come for the quiet time, and the event covers all of them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditsInQuickSuccessStartOneRunAfterTheyStop()
    {
        var document = Long();
        var paginator = SlicedPaginator(document);
        FlowInternals.SetRefreshDelay(paginator, TimeSpan.FromMilliseconds(QuietMilliseconds));
        var changes = new List<PagesChangedEventArgs>();
        var frame = Frame(paginator, changes);
        var copied = FlowInternals.CopiedBlockCount;
        var hosts = FlowInternals.DocumentHostCount;

        SetText(document, Middle, Lines(ParagraphLines, 'x'));
        PumpFor(TimeSpan.FromMilliseconds(PumpMilliseconds));
        await Assert.That(FlowInternals.DocumentHostCount).IsEqualTo(hosts);

        SetText(document, Middle, Lines(ParagraphLines, 'y'));
        PumpFor(TimeSpan.FromMilliseconds(PumpMilliseconds));
        await Assert.That(FlowInternals.DocumentHostCount).IsEqualTo(hosts);

        Dispatcher.PushFrame(frame);

        // A run copies the edited block once.
        var runs = FlowInternals.CopiedBlockCount - copied;

        var expected = Synchronous(Middle, Lines(ParagraphLines, 'y'));
        await Assert.That(runs).IsEqualTo(1);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(expected.Changes[0].Start);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(expected.Columns);
    }

    /// <summary>Creates a paginator of a document whose pages were computed, with slices that last no time and no wait before the repagination.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The paginator.</returns>
    private static DocumentPaginator SlicedPaginator(FlowDocument document)
    {
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        FlowInternals.SetSliceBudget(paginator, TimeSpan.Zero);
        FlowInternals.SetRefreshDelay(paginator, TimeSpan.Zero);
        return paginator;
    }

    /// <summary>Subscribes to <c>PagesChanged</c> and makes a frame that ends when the first event arrives or when the wait gives up.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="changes">Receives the events.</param>
    /// <returns>The frame, which is not pushed yet.</returns>
    private static DispatcherFrame Frame(DocumentPaginator paginator, List<PagesChangedEventArgs> changes)
    {
        var frame = new DispatcherFrame();
        paginator.PagesChanged += (_, e) =>
        {
            changes.Add(e);
            frame.Continue = false;
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(GiveUpSeconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        return frame;
    }

    /// <summary>Lets the dispatcher run for a time.</summary>
    /// <param name="time">The time.</param>
    private static void PumpFor(TimeSpan time)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = time };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Makes the same edit in a document of its own and paginates it without slices.</summary>
    /// <param name="index">The index of the paragraph.</param>
    /// <param name="text">The new text.</param>
    /// <returns>The events that the pagination raised and the columns it cut.</returns>
    private static (List<PagesChangedEventArgs> Changes, string Columns) Synchronous(int index, string text)
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var changes = new List<PagesChangedEventArgs>();
        paginator.PagesChanged += (_, e) => changes.Add(e);
        SetText(document, index, text);
        _ = paginator.PageCount;
        return (changes, FlowInternals.DescribeColumns(paginator));
    }

    /// <summary>Creates a document of paragraphs of two lines each.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument Long()
    {
        var document = Document();
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + (index % LettersInUse))));
        }

        return document;
    }
}

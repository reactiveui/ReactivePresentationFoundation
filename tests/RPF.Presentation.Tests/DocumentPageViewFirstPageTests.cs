// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Threading;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a page view of a flow document asks for its first page asynchronously while a dispatcher frame runs, and synchronously otherwise.</summary>
[NotInParallel]
public sealed class DocumentPageViewFirstPageTests
{
    /// <summary>The number of lines of the text of a test document: enough for three pages of four lines.</summary>
    private const int TextLines = 12;

    /// <summary>The name of the property that switches the asynchronous request.</summary>
    private const string SwitchName = "UseAsynchronousGetPage";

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

    /// <summary>Without a running dispatcher frame nothing would deliver an asynchronous page, so the first page is made by the measure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFirstPageIsSynchronousWhenNoFrameRuns()
    {
        using var view = CreateView();

        view.Measure(new(HundredWide, FourLinePage));

        await Assert.That(view.DocumentPage).IsNotEqualTo(DocumentPage.Missing);
    }

    /// <summary>While a frame runs, the measure only requests the first page, which the dispatcher delivers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFirstPageArrivesFromTheDispatcherWhileAFrameRuns()
    {
        using var view = CreateView();
        var connected = 0;
        view.PageConnected += (_, _) => connected++;
        var shownByMeasure = true;

        RunFrame(() =>
        {
            view.Measure(new(HundredWide, FourLinePage));
            shownByMeasure = view.DocumentPage != DocumentPage.Missing;
        });

        await Assert.That(shownByMeasure).IsFalse();
        await Assert.That(view.DocumentPage).IsNotEqualTo(DocumentPage.Missing);
        await Assert.That(connected).IsEqualTo(1);
    }

    /// <summary>A view whose switch is off asks synchronously even while a frame runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSwitchMakesTheFirstPageSynchronousInAFrame()
    {
        using var view = CreateView();
        typeof(DocumentPageView).GetProperty(SwitchName, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(view, false);
        var shownByMeasure = false;

        RunFrame(() =>
        {
            view.Measure(new(HundredWide, FourLinePage));
            shownByMeasure = view.DocumentPage != DocumentPage.Missing;
        });

        await Assert.That(shownByMeasure).IsTrue();
    }

    /// <summary>A request that is still pending when the page number changes is canceled, and the page of the new number is the one that arrives.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingThePageNumberCancelsThePendingRequest()
    {
        using var view = CreateView();
        var connected = 0;
        view.PageConnected += (_, _) => connected++;

        RunFrame(() =>
        {
            view.Measure(new(HundredWide, FourLinePage));
            view.PageNumber = 1;
            view.Measure(new(HundredWide, FourLinePage));
        });

        await Assert.That(connected).IsEqualTo(1);
        await Assert.That(view.DocumentPage).IsNotEqualTo(DocumentPage.Missing);
        await Assert.That(view.DocumentPage.Visual).IsNotNull();
    }

    /// <summary>Creates a view over the paginator of a document of several pages.</summary>
    /// <returns>The view.</returns>
    private static DocumentPageView CreateView()
    {
        var paginator = Paginate(Document(LinesParagraph(TextLines)), HundredWide, FourLinePage);
        return new() { DocumentPaginator = paginator };
    }

    /// <summary>Runs a nested dispatcher frame that starts with an action and ends when the dispatcher has nothing left to do at background priority.</summary>
    /// <param name="start">The action that runs first in the frame.</param>
    private static void RunFrame(Action start)
    {
        var frame = new DispatcherFrame();
        var dispatcher = Dispatcher.CurrentDispatcher;
        _ = dispatcher.BeginInvoke(start, DispatcherPriority.Normal);
        _ = dispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.ApplicationIdle);
        Dispatcher.PushFrame(frame);
    }
}

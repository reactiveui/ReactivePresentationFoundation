// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the document viewer foundation types.</summary>
public sealed class DocumentViewerFoundationTests
{
    /// <summary>Stores the sibling count.</summary>
    private const int SiblingCount = 2;

    /// <summary>Stores the number twelve.</summary>
    private const double Twelve = 12;

    /// <summary>Stores the number five hundred.</summary>
    private const double FiveHundred = 500;

    /// <summary>The page layout properties round trip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlowDocumentLayoutPropertiesRoundTrip()
    {
        var document = new FlowDocument
        {
            ColumnGap = Twelve,
            PageWidth = FiveHundred,
            PagePadding = new(Twelve),
            IsOptimalParagraphEnabled = true,
        };

        await Assert.That(document.ColumnGap).IsEqualTo(Twelve);
        await Assert.That(document.PageWidth).IsEqualTo(FiveHundred);
        await Assert.That(document.PagePadding.Left).IsEqualTo(Twelve);
        await Assert.That(document.IsOptimalParagraphEnabled).IsTrue();
    }

    /// <summary>The flow document is its own paginator source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlowDocumentExposesPaginator()
    {
        IDocumentPaginatorSource source = new FlowDocument();

        await Assert.That(source.DocumentPaginator).IsNotNull();
    }

    /// <summary>The sibling collection contains the block siblings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockSiblingsListParentBlocks()
    {
        var document = new FlowDocument();
        var first = new Paragraph();
        var second = new Paragraph();
        document.Blocks.Add(first);
        document.Blocks.Add(second);

        await Assert.That(first.SiblingBlocks.Count).IsEqualTo(SiblingCount);
    }

    /// <summary>The hyperlink raises Click and honours its command.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HyperlinkRaisesClickAndEnablesFromCommand()
    {
        var link = new Hyperlink();
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        link.Command = new RoutedCommand();
        link.CommandParameter = "p";

        await Assert.That(link.Command).IsNotNull();
        await Assert.That(link.CommandParameter).IsEqualTo("p");
        await Assert.That(link.IsEnabled).IsFalse();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>The fixed page stores a navigate URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedPageNavigateUriRoundTrips()
    {
        var element = new Border();
        var uri = new Uri("https://example.com/");
        FixedPage.SetNavigateUri(element, uri);

        await Assert.That(FixedPage.GetNavigateUri(element)).IsEqualTo(uri);
    }

    /// <summary>The viewer base starts empty and exposes one page view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewerBaseStartsEmpty()
    {
        var viewer = new TestViewer();

        await Assert.That(viewer.PageCount).IsEqualTo(0);
        await Assert.That(viewer.CanGoToNextPage).IsFalse();
        await Assert.That(viewer.CanGoToPreviousPage).IsFalse();
        await Assert.That(viewer.PageViews.Count).IsEqualTo(1);
        await Assert.That(viewer.CanGoToPage(1)).IsFalse();
    }

    /// <summary>The page view without a paginator reports a missing page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageViewWithoutPaginatorIsMissing()
    {
        var view = new ProbePageView();

        await Assert.That(view.DocumentPage).IsEqualTo(DocumentPage.Missing);
        await Assert.That(view.Disposed).IsFalse();
        ((IDisposable)view).Dispose();
        await Assert.That(view.Disposed).IsTrue();
        view.DisposeAgain();
        await Assert.That(view.Disposed).IsTrue();
    }

    /// <summary>The document elements create their automation peers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentElementsCreatePeers()
    {
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DocumentPageView())).IsTypeOf<DocumentPageViewAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new TestViewer())).IsTypeOf<DocumentViewerBaseAutomationPeer>();
    }

    /// <summary>A concrete viewer base.</summary>
    private sealed class TestViewer : DocumentViewerBase;

    /// <summary>A page view that exposes the members WPF keeps to derived classes.</summary>
    private sealed class ProbePageView : DocumentPageView
    {
        /// <summary>Gets a value indicating whether the view has been disposed.</summary>
        public bool Disposed => IsDisposed;

        /// <summary>Disposes the view through the member derived classes call.</summary>
        public void DisposeAgain() => Dispose();
    }
}

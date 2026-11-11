// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the document and flow document page viewers.</summary>
public sealed class DocumentViewerTests
{
    /// <summary>Stores the default zoom.</summary>
    private const double DefaultZoom = 100;

    /// <summary>Stores a zoom above the maximum.</summary>
    private const double ExcessiveZoom = 100_000;

    /// <summary>Stores a zoom below the minimum.</summary>
    private const double TinyZoom = 1;

    /// <summary>Stores the expected maximum zoom.</summary>
    private const double MaximumZoom = 5000;

    /// <summary>Stores the expected minimum zoom.</summary>
    private const double MinimumZoom = 5;

    /// <summary>Stores the zoom after one increase from the default.</summary>
    private const double NextZoomLevel = 125;

    /// <summary>Stores the zoom after one decrease from the default.</summary>
    private const double PreviousZoomLevel = 75;

    /// <summary>Stores an invalid page count.</summary>
    private const int InvalidPageCount = 33;

    /// <summary>Stores the default page-viewer maximum zoom.</summary>
    private const double PageViewerMaxZoom = 200;

    /// <summary>Stores a custom page-viewer zoom increment.</summary>
    private const double CustomIncrement = 25;

    /// <summary>Stores a page-viewer zoom above the range.</summary>
    private const double PageViewerExcessZoom = 500;

    /// <summary>Stores a page-viewer maximum smaller than the minimum.</summary>
    private const double SmallMaxZoom = 10;

    /// <summary>Stores the divisor shrinking the maximum below the minimum.</summary>
    private const double SmallMaxDivisor = 2;

    /// <summary>Stores the default zoom increment.</summary>
    private const double DefaultIncrement = 10;

    /// <summary>The viewer exposes WPF defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerHasDefaults()
    {
        var viewer = new DocumentViewer();

        await Assert.That(viewer.Zoom).IsEqualTo(DefaultZoom);
        await Assert.That(viewer.MaxPagesAcross).IsEqualTo(1);
        await Assert.That(viewer.ShowPageBorders).IsTrue();
        await Assert.That(viewer.CanIncreaseZoom).IsTrue();
        await Assert.That(viewer.CanDecreaseZoom).IsTrue();
        await Assert.That(viewer.CanMoveUp).IsFalse();
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0.0);
    }

    /// <summary>Zoom is coerced to its range and the limit flags follow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerZoomIsCoerced()
    {
        var viewer = new DocumentViewer { Zoom = ExcessiveZoom };
        await Assert.That(viewer.Zoom).IsEqualTo(MaximumZoom);
        await Assert.That(viewer.CanIncreaseZoom).IsFalse();

        viewer.Zoom = TinyZoom;
        await Assert.That(viewer.Zoom).IsEqualTo(MinimumZoom);
        await Assert.That(viewer.CanDecreaseZoom).IsFalse();
    }

    /// <summary>Zoom commands step through the zoom levels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerZoomStepsThroughLevels()
    {
        var viewer = new DocumentViewer();
        viewer.IncreaseZoom();
        await Assert.That(viewer.Zoom).IsEqualTo(NextZoomLevel);

        viewer.Zoom = DefaultZoom;
        viewer.DecreaseZoom();
        await Assert.That(viewer.Zoom).IsEqualTo(PreviousZoomLevel);
    }

    /// <summary>Invalid values are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerRejectsInvalidValues()
    {
        var viewer = new DocumentViewer();

        await Assert.That(() => viewer.MaxPagesAcross = InvalidPageCount).Throws<ArgumentException>();
        await Assert.That(() => viewer.HorizontalPageSpacing = -1).Throws<ArgumentException>();
        await Assert.That(() => viewer.FitToMaxPagesAcross(0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Scrolling without extent leaves the offsets at zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerOffsetsStayZeroWithoutExtent()
    {
        var viewer = new DocumentViewer();
        viewer.MoveDown();
        viewer.MoveRight();

        await Assert.That(viewer.VerticalOffset).IsEqualTo(0.0);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(0.0);
    }

    /// <summary>The viewer commands are distinct and named.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerCommandsAreNamed()
    {
        await Assert.That(DocumentViewer.FitToWidthCommand.Name).IsEqualTo("FitToWidth");
        await Assert.That(DocumentViewer.FitToHeightCommand).IsNotEqualTo(DocumentViewer.FitToWidthCommand);
        await Assert.That(DocumentViewer.ViewThumbnailsCommand.Name).IsEqualTo("ViewThumbnails");
    }

    /// <summary>The viewer creates its automation peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentViewerCreatesPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new DocumentViewer());

        await Assert.That(peer).IsTypeOf<DocumentViewerAutomationPeer>();
    }

    /// <summary>The page viewer exposes WPF defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlowDocumentPageViewerHasDefaults()
    {
        var viewer = new FlowDocumentPageViewer();

        await Assert.That(viewer.Zoom).IsEqualTo(DefaultZoom);
        await Assert.That(viewer.MaxZoom).IsEqualTo(PageViewerMaxZoom);
        await Assert.That(viewer.ZoomIncrement).IsEqualTo(DefaultIncrement);
        await Assert.That(viewer.IsSelectionActive).IsFalse();
    }

    /// <summary>Zoom steps by the increment and stops at the limits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlowDocumentPageViewerZoomRespectsRange()
    {
        var viewer = new FlowDocumentPageViewer { ZoomIncrement = CustomIncrement };
        viewer.IncreaseZoom();
        await Assert.That(viewer.Zoom).IsEqualTo(DefaultZoom + CustomIncrement);

        viewer.Zoom = PageViewerExcessZoom;
        await Assert.That(viewer.Zoom).IsEqualTo(PageViewerMaxZoom);
        await Assert.That(viewer.CanIncreaseZoom).IsFalse();

        viewer.MinZoom = SmallMaxZoom;
        viewer.MaxZoom = SmallMaxZoom / SmallMaxDivisor;
        await Assert.That(viewer.MaxZoom).IsEqualTo(SmallMaxZoom);
    }

    /// <summary>The page viewer creates its automation peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlowDocumentPageViewerCreatesPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new FlowDocumentPageViewer());

        await Assert.That(peer).IsTypeOf<FlowDocumentPageViewerAutomationPeer>();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the flow document scroll viewer and reader.</summary>
public sealed class FlowDocumentViewerTests
{
    /// <summary>Stores the default zoom.</summary>
    private const double DefaultZoom = 100;

    /// <summary>Stores the default minimum zoom.</summary>
    private const double DefaultMinZoom = 80;

    /// <summary>Stores the default maximum zoom.</summary>
    private const double DefaultMaxZoom = 200;

    /// <summary>Stores the default zoom increment.</summary>
    private const double DefaultIncrement = 10;

    /// <summary>Stores a zoom above the maximum.</summary>
    private const double ExcessiveZoom = 5000;

    /// <summary>Stores a zoom below the minimum.</summary>
    private const double TinyZoom = 1;

    /// <summary>Stores the number of supported views.</summary>
    private const int SupportedViewCount = 3;

    /// <summary>Stores a viewing mode outside the enumeration.</summary>
    private const FlowDocumentReaderViewingMode InvalidMode = (FlowDocumentReaderViewingMode)7;

    /// <summary>The scroll viewer exposes WPF defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollViewerHasDefaults()
    {
        var viewer = new FlowDocumentScrollViewer();

        await Assert.That(viewer.Zoom).IsEqualTo(DefaultZoom);
        await Assert.That(viewer.MinZoom).IsEqualTo(DefaultMinZoom);
        await Assert.That(viewer.MaxZoom).IsEqualTo(DefaultMaxZoom);
        await Assert.That(viewer.ZoomIncrement).IsEqualTo(DefaultIncrement);
        await Assert.That(viewer.IsSelectionEnabled).IsTrue();
        await Assert.That(viewer.IsToolBarVisible).IsFalse();
        await Assert.That(viewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(viewer.Document).IsNull();
        await Assert.That(viewer.Selection).IsNull();
    }

    /// <summary>The scroll viewer coerces zoom and reports whether it can change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollViewerCoercesZoom()
    {
        var viewer = new FlowDocumentScrollViewer { Zoom = ExcessiveZoom };

        await Assert.That(viewer.Zoom).IsEqualTo(DefaultMaxZoom);
        await Assert.That(viewer.CanIncreaseZoom).IsFalse();
        await Assert.That(viewer.CanDecreaseZoom).IsTrue();

        viewer.Zoom = TinyZoom;

        await Assert.That(viewer.Zoom).IsEqualTo(DefaultMinZoom);
        await Assert.That(viewer.CanDecreaseZoom).IsFalse();

        viewer.IncreaseZoom();

        await Assert.That(viewer.Zoom).IsEqualTo(DefaultMinZoom + DefaultIncrement);
    }

    /// <summary>The scroll viewer exposes a selection and logical child once a document is set.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollViewerHostsDocument()
    {
        var document = new FlowDocument(new Paragraph(new Run("text")));
        var viewer = new FlowDocumentScrollViewer { Document = document };

        await Assert.That(viewer.Selection).IsNotNull();
        await Assert.That(ReferenceEquals(viewer.Document, document)).IsTrue();

        viewer.Document = null;

        await Assert.That(viewer.Selection).IsNull();
    }

    /// <summary>The scroll viewer creates the document automation peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollViewerCreatesAutomationPeer()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new FlowDocumentScrollViewer());

        await Assert.That(peer).IsTypeOf<FlowDocumentScrollViewerAutomationPeer>();
        await Assert.That(peer!.GetAutomationControlType()).IsEqualTo(AutomationControlType.Document);
    }

    /// <summary>The reader exposes WPF defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderHasDefaults()
    {
        var reader = new FlowDocumentReader();

        await Assert.That(reader.ViewingMode).IsEqualTo(FlowDocumentReaderViewingMode.Page);
        await Assert.That(reader.IsPageViewEnabled).IsTrue();
        await Assert.That(reader.IsTwoPageViewEnabled).IsTrue();
        await Assert.That(reader.IsScrollViewEnabled).IsTrue();
        await Assert.That(reader.IsFindEnabled).IsTrue();
        await Assert.That(reader.IsPrintEnabled).IsTrue();
        await Assert.That(reader.PageCount).IsEqualTo(0);
        await Assert.That(reader.Zoom).IsEqualTo(DefaultZoom);
        await Assert.That(reader.Selection).IsNull();
        await Assert.That(FlowDocumentReader.SwitchViewingModeCommand.Name).IsEqualTo("SwitchViewingMode");
    }

    /// <summary>The reader switches modes, rejects invalid modes and keeps one mode enabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderSwitchesViewingMode()
    {
        var reader = new FlowDocumentReader();

        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.Scroll);
        await Assert.That(reader.ViewingMode).IsEqualTo(FlowDocumentReaderViewingMode.Scroll);

        reader.IsPageViewEnabled = false;
        reader.IsTwoPageViewEnabled = false;
        reader.IsScrollViewEnabled = false;
        await Assert.That(reader.IsScrollViewEnabled).IsTrue();

        await Assert.That(() => reader.SwitchViewingMode(InvalidMode)).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>The reader tracks pages from the document and clamps zoom.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderTracksDocumentAndZoom()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var reader = new FlowDocumentReader { Document = new(new Paragraph(new Run("text"))) };

            await Assert.That(reader.PageCount).IsGreaterThanOrEqualTo(0);

            reader.Zoom = ExcessiveZoom;
            await Assert.That(reader.Zoom).IsEqualTo(DefaultMaxZoom);
            await Assert.That(reader.CanIncreaseZoom).IsFalse();

            reader.ViewingMode = FlowDocumentReaderViewingMode.Scroll;
            await Assert.That(reader.Selection).IsNotNull();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>The reader peer implements the multiple view pattern.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderPeerSupportsMultipleViews()
    {
        var reader = new FlowDocumentReader();
        var peer = UIElementAutomationPeer.CreatePeerForElement(reader);

        await Assert.That(peer).IsTypeOf<FlowDocumentReaderAutomationPeer>();

        var provider = (IMultipleViewProvider)peer!.GetPattern(PatternInterface.MultipleView)!;
        var views = provider.GetSupportedViews();
        await Assert.That(views.Length).IsEqualTo(SupportedViewCount);

        provider.SetCurrentView(views[^1]);
        await Assert.That(reader.ViewingMode).IsEqualTo(FlowDocumentReaderViewingMode.Scroll);
        await Assert.That(provider.CurrentView).IsEqualTo(views[^1]);
    }
}

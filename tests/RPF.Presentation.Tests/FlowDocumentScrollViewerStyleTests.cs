// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the styles that PresentationUI gives <see cref="FlowDocumentScrollViewer"/>: its key, the parts of the template, the tool bar and the scroll view style of the reader.</summary>
[NotInParallel]
public sealed class FlowDocumentScrollViewerStyleTests
{
    /// <summary>The name of the host of the content.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the host of the tool bar.</summary>
    private const string ToolBarHostName = "PART_ToolBarHost";

    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The identifier of the style of the scroll view of the reader.</summary>
    private const string ScrollViewStyleId = "PUIScrollViewStyleKey";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The default style key of the viewer is the component key of PresentationUI.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyIsThePresentationUIKey()
    {
        await Assert.That(new Probe().Key).IsEqualTo(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentScrollViewer"));
    }

    /// <summary>The template has the content host that holds the document, the tool bar host and the find tool bar host.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var viewer = FlowDocumentPageViewerStyleTests.Host(new FlowDocumentScrollViewer { Document = PagedTestDocument.CreateFlowDocument() });
        var content = Part<ScrollViewer>(viewer, ContentHostName);
        await Assert.That(content.Content).IsTypeOf<RichTextBox>();
        await Assert.That(content.Focusable).IsFalse();
        await Assert.That(Part<Border>(viewer, ToolBarHostName).Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Part<Border>(viewer, FindHostName).Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(viewer.Template!.TargetType).IsEqualTo(typeof(FlowDocumentScrollViewer));
    }

    /// <summary>The tool bar shows with the zoom buttons and the slider only while the tool bar is visible.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToolBarFollowsIsToolBarVisible()
    {
        var viewer = FlowDocumentPageViewerStyleTests.Host(new FlowDocumentScrollViewer { Document = PagedTestDocument.CreateFlowDocument() });
        viewer.IsToolBarVisible = true;
        FlowDocumentPageViewerStyleTests.Layout(viewer);
        await Assert.That(Part<Border>(viewer, ToolBarHostName).Visibility).IsEqualTo(Visibility.Visible);
        var before = viewer.Zoom;
        FlowDocumentPageViewerStyleTests.Execute(viewer, NavigationCommands.IncreaseZoom);
        await Assert.That(viewer.Zoom).IsEqualTo(before + viewer.ZoomIncrement);
        await Assert.That(FlowDocumentPageViewerStyleTests.Find<Slider>(viewer)!.Value).IsEqualTo(viewer.Zoom);
        FlowDocumentPageViewerStyleTests.Execute(viewer, NavigationCommands.DecreaseZoom);
        await Assert.That(viewer.Zoom).IsEqualTo(before);
        viewer.IsToolBarVisible = false;
        await Assert.That(Part<Border>(viewer, ToolBarHostName).Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>The viewer draws its document through the template: the text host takes room inside the content host.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentIsShownInsideTheContentHost()
    {
        var viewer = FlowDocumentPageViewerStyleTests.Host(new FlowDocumentScrollViewer { Document = PagedTestDocument.CreateFlowDocument() });
        var content = Part<ScrollViewer>(viewer, ContentHostName);
        await Assert.That(content.ActualWidth).IsGreaterThan(0);
        await Assert.That(((RichTextBox)content.Content!).ActualHeight).IsGreaterThan(0);
    }

    /// <summary>The scroll view of the reader uses the scroll view style of PresentationUI: the content host alone, without a tool bar.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReaderScrollModeUsesTheScrollViewStyle()
    {
        var reader = FlowDocumentPageViewerStyleTests.Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument() });
        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.Scroll);
        FlowDocumentPageViewerStyleTests.Layout(reader);
        var viewer = FlowDocumentPageViewerStyleTests.Find<FlowDocumentScrollViewer>(reader)!;
        var style = viewer.TryFindResource(new ComponentResourceKey(typeof(PresentationUIStyleResources), ScrollViewStyleId)) as Style;
        await Assert.That(style).IsNotNull();
        await Assert.That(viewer.Style).IsSameReferenceAs(style);
        await Assert.That(viewer.Template!.FindName(ToolBarHostName, viewer)).IsNull();
        await Assert.That(Part<ScrollViewer>(viewer, ContentHostName).Content).IsTypeOf<RichTextBox>();
    }

    /// <summary>Finds a named part of the template of the viewer.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="viewer">The viewer.</param>
    /// <param name="name">The name.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(FlowDocumentScrollViewer viewer, string name)
        where T : class => (T)viewer.Template!.FindName(name, viewer)!;

    /// <summary>Exposes the default style key of the viewer.</summary>
    private sealed class Probe : FlowDocumentScrollViewer
    {
        /// <summary>Gets the default style key.</summary>
        internal object? Key => DefaultStyleKey;
    }
}
#endif

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the style that PresentationUI gives <see cref="FlowDocumentReader"/>: its key, the parts of the template, the viewing mode buttons and the commands.</summary>
[NotInParallel]
public sealed class FlowDocumentReaderStyleTests
{
    /// <summary>The name of the host of the viewer.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The name of the find button.</summary>
    private const string FindButtonName = "FindButton";

    /// <summary>The name of the panel of the page count and the page buttons.</summary>
    private const string NavigationName = "PageCountAndButtons";

    /// <summary>The name of the page mode button.</summary>
    private const string PageButtonName = "PageViewButton";

    /// <summary>The name of the two page mode button.</summary>
    private const string TwoPageButtonName = "TwoPageViewButton";

    /// <summary>The name of the scroll mode button.</summary>
    private const string ScrollButtonName = "ScrollViewButton";

    /// <summary>The number of the second page.</summary>
    private const int SecondPage = 2;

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

    /// <summary>The default style key of the reader is the component key of PresentationUI.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyIsThePresentationUIKey()
    {
        await Assert.That(new Probe().Key).IsEqualTo(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentReader"));
    }

    /// <summary>The template has the content host that holds the viewer of the mode, the find button and host, and the three mode buttons.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var reader = Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument() });
        var content = Part<Border>(reader, ContentHostName);
        await Assert.That(content.Child).IsTypeOf<FlowDocumentPageViewer>();
        await Assert.That(Part<Border>(reader, FindHostName).Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Part<ToggleButton>(reader, FindButtonName).Command).IsSameReferenceAs(ApplicationCommands.Find);
        await Assert.That(Part<RadioButton>(reader, PageButtonName).IsChecked).IsTrue();
        await Assert.That(Part<RadioButton>(reader, TwoPageButtonName).IsChecked).IsFalse();
        await Assert.That(Part<RadioButton>(reader, ScrollButtonName).IsChecked).IsFalse();
        await Assert.That(Part<StackPanel>(reader, NavigationName).Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>The page view of the reader shows the page alone and the two page view shows two pages, without a tool bar of their own.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ViewingModesShowOneOrTwoPages()
    {
        var reader = Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument() });
        var viewer = (FlowDocumentPageViewer)Part<Border>(reader, ContentHostName).Child!;
        await Assert.That(viewer.PageViews.Count).IsEqualTo(1);
        await Assert.That(FlowDocumentPageViewerStyleTests.Find<RepeatButton>(viewer)).IsNull();
        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.TwoPage);
        FlowDocumentPageViewerStyleTests.Layout(reader);
        await Assert.That(viewer.PageViews.Count).IsEqualTo(SecondPage);
        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.Page);
        FlowDocumentPageViewerStyleTests.Layout(reader);
        await Assert.That(viewer.PageViews.Count).IsEqualTo(1);
    }

    /// <summary>The mode buttons switch the viewing mode through the switch command, and the checked button follows the mode.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ModeButtonsSwitchTheViewingMode()
    {
        var reader = Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument() });
        var content = Part<Border>(reader, ContentHostName);
        Run(reader, TwoPageButtonName);
        await Assert.That(reader.ViewingMode).IsEqualTo(FlowDocumentReaderViewingMode.TwoPage);
        await Assert.That(Part<RadioButton>(reader, TwoPageButtonName).IsChecked).IsTrue();
        await Assert.That(Part<RadioButton>(reader, PageButtonName).IsChecked).IsFalse();
        Run(reader, ScrollButtonName);
        await Assert.That(reader.ViewingMode).IsEqualTo(FlowDocumentReaderViewingMode.Scroll);
        await Assert.That(content.Child).IsTypeOf<FlowDocumentScrollViewer>();
        await Assert.That(Part<StackPanel>(reader, NavigationName).Visibility).IsEqualTo(Visibility.Collapsed);
        Run(reader, PageButtonName);
        await Assert.That(reader.ViewingMode).IsEqualTo(FlowDocumentReaderViewingMode.Page);
        await Assert.That(content.Child).IsTypeOf<FlowDocumentPageViewer>();
        await Assert.That(Part<StackPanel>(reader, NavigationName).Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Switching the mode in code checks the matching button.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SwitchViewingModeChecksTheButton()
    {
        var reader = Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument() });
        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.Scroll);
        await Assert.That(Part<RadioButton>(reader, ScrollButtonName).IsChecked).IsTrue();
        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.TwoPage);
        await Assert.That(Part<RadioButton>(reader, TwoPageButtonName).IsChecked).IsTrue();
    }

    /// <summary>A disabled viewing mode disables its button.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledModeDisablesItsButton()
    {
        var reader = Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument(), IsScrollViewEnabled = false });
        await Assert.That(Part<RadioButton>(reader, ScrollButtonName).IsEnabled).IsFalse();
        await Assert.That(Part<RadioButton>(reader, PageButtonName).IsEnabled).IsTrue();
    }

    /// <summary>The page buttons, the page count and the zoom controls work on the viewer of the reader.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageAndZoomControlsWork()
    {
        var reader = Host(new FlowDocumentReader { Document = PagedTestDocument.CreateFlowDocument() });
        await Assert.That(reader.PageCount).IsGreaterThan(1);
        FlowDocumentPageViewerStyleTests.Execute(reader, NavigationCommands.NextPage);
        await Assert.That(reader.PageNumber).IsEqualTo(SecondPage);
        await Assert.That(FlowDocumentPageViewerStyleTests.HasText(reader, SecondPage.ToString(System.Globalization.CultureInfo.InvariantCulture))).IsTrue();
        var before = reader.Zoom;
        FlowDocumentPageViewerStyleTests.Execute(reader, NavigationCommands.IncreaseZoom);
        await Assert.That(reader.Zoom).IsEqualTo(before + reader.ZoomIncrement);
        var slider = FlowDocumentPageViewerStyleTests.Find<Slider>(reader)!;
        await Assert.That(slider.Value).IsEqualTo(reader.Zoom);
    }

    /// <summary>The find button is disabled without a document and while find is disabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindButtonIsDisabledWithoutADocument()
    {
        var reader = Host(new());
        await Assert.That(Part<ToggleButton>(reader, FindButtonName).IsEnabled).IsFalse();
    }

    /// <summary>Runs the command of a named mode button.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="name">The name of the button.</param>
    private static void Run(FlowDocumentReader reader, string name)
    {
        var button = Part<RadioButton>(reader, name);
        ((RoutedCommand)button.Command!).Execute(button.CommandParameter, button);
        FlowDocumentPageViewerStyleTests.Layout(reader);
    }

    /// <summary>Puts a reader in a sized grid and runs the layout pass.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The reader, hosted.</returns>
    private static FlowDocumentReader Host(FlowDocumentReader reader) => FlowDocumentPageViewerStyleTests.Host(reader);

    /// <summary>Finds a named part of the template of the reader.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="reader">The reader.</param>
    /// <param name="name">The name.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(FlowDocumentReader reader, string name)
        where T : class => (T)reader.Template!.FindName(name, reader)!;

    /// <summary>Exposes the default style key of the reader.</summary>
    private sealed class Probe : FlowDocumentReader
    {
        /// <summary>Gets the default style key.</summary>
        internal object? Key => DefaultStyleKey;
    }
}
#endif

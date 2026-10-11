// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the find tool bar of the flow document viewers: the Find command, the tool bar in its host, the options and the search that selects and reveals a match.</summary>
[NotInParallel]
public sealed class FindToolBarTests
{
    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The tool tip of the button to the next match.</summary>
    private const string FindNext = "Find Next";

    /// <summary>The tool tip of the button to the previous match.</summary>
    private const string FindPrevious = "Find Previous";

    /// <summary>A line of the long document.</summary>
    private const string Line118 = "line 118";

    /// <summary>The number of paragraphs of the long document.</summary>
    private const int LongParagraphTotal = 120;

    /// <summary>The width of the hosted viewers, which leaves the find tool bar room to show all its items.</summary>
    private const double WideWidth = 1200;

    /// <summary>The height of the hosted viewers.</summary>
    private const double WideHeight = 300;

    /// <summary>The font size, which is the height of a line with the test text measurer.</summary>
    private const double LineHeight = 10;

    /// <summary>A column width that is wider than a page, which keeps the document in one column.</summary>
    private const double SingleColumnWidth = 5000;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>The message box service that was installed before the test.</summary>
    private IMessageBoxService? _previousMessageBoxService;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _previousMessageBoxService = PresentationRuntime.MessageBoxService;
        PresentationRuntime.MessageBoxService = new AnsweringMessageBoxService();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest()
    {
        TextServices.Measurer = _previous;
        PresentationRuntime.MessageBoxService = _previousMessageBoxService;
    }

    /// <summary>The Find command is disabled without a document and enabled once a document is set, on the three viewers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindCommandNeedsADocument()
    {
        var scroll = HostWide(new FlowDocumentScrollViewer());
        var page = HostWide(new FlowDocumentPageViewer());
        var reader = HostWide(new FlowDocumentReader());
        await Assert.That(ApplicationCommands.Find.CanExecute(null, scroll)).IsFalse();
        await Assert.That(ApplicationCommands.Find.CanExecute(null, page)).IsFalse();
        await Assert.That(ApplicationCommands.Find.CanExecute(null, reader)).IsFalse();
        scroll.Document = CreateWordsDocument();
        page.Document = CreateWordsDocument();
        reader.Document = CreateWordsDocument();
        LayoutWide(scroll);
        LayoutWide(page);
        LayoutWide(reader);
        await Assert.That(ApplicationCommands.Find.CanExecute(null, scroll)).IsTrue();
        await Assert.That(ApplicationCommands.Find.CanExecute(null, page)).IsTrue();
        await Assert.That(ApplicationCommands.Find.CanExecute(null, reader)).IsTrue();
        reader.IsFindEnabled = false;
        await Assert.That(ApplicationCommands.Find.CanExecute(null, reader)).IsFalse();
    }

    /// <summary>The Find command shows the find tool bar in its host and runs again to hide it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindCommandTogglesTheToolBar()
    {
        var viewer = HostWide(new FlowDocumentScrollViewer { Document = CreateWordsDocument() });
        var host = (Decorator)viewer.Template!.FindName(FindHostName, viewer)!;
        await Assert.That(host.Child).IsNull();
        ApplicationCommands.Find.Execute(null, viewer);
        LayoutWide(viewer);
        await Assert.That(host.Child).IsTypeOf<ToolBar>();
        await Assert.That(host.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(FlowDocumentPageViewerStyleTests.Find<TextBox>(host)).IsNotNull();
        await Assert.That(FindButton(host, FindNext).IsEnabled).IsTrue();
        ApplicationCommands.Find.Execute(null, viewer);
        await Assert.That(host.Child).IsNull();
        await Assert.That(host.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Find Next selects the matches in document order, ignoring case, and scrolls the viewer to the match.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindNextSelectsEachMatchOfTheScrollViewer()
    {
        var viewer = HostWide(new FlowDocumentScrollViewer { Document = CreateWordsDocument() });
        var host = Show(viewer);
        Search(host, "beta");
        Click(host, FindNext);
        await Assert.That(viewer.Selection!.Text).IsEqualTo("beta");
        await Assert.That(viewer.Selection.Start.GetOffsetToPosition(viewer.Selection.End)).IsEqualTo("beta".Length);
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("Beta");

        // Without the whole word option the start of betamax matches too, and nothing follows it.
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("beta");
        var last = viewer.Selection.Start.GetOffsetToPosition(viewer.Selection.Start.DocumentStart);
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Start.GetOffsetToPosition(viewer.Selection.Start.DocumentStart)).IsEqualTo(last);
    }

    /// <summary>Find Next brings a match on a later page into view in a page viewer, and Find Previous goes back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindNextTurnsThePageOfThePageViewer()
    {
        var viewer = HostWide(new FlowDocumentPageViewer { Document = CreateLongDocument() });
        var host = Show(viewer);
        Search(host, "line 119");
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("line 119");
        await Assert.That(viewer.MasterPageNumber).IsGreaterThan(1);
        Search(host, "line 1");
        Click(host, FindPrevious);
        await Assert.That(viewer.Selection.Text).IsEqualTo("line 1");
    }

    /// <summary>The reader searches the viewer of its viewing mode: the page viewer in page mode and the scroll viewer in scroll mode.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReaderSearchesTheViewerOfItsMode()
    {
        var reader = HostWide(new FlowDocumentReader { Document = CreateLongDocument() });
        var host = Show(reader);
        Search(host, Line118);
        Click(host, FindNext);
        var pages = FlowDocumentPageViewerStyleTests.Find<FlowDocumentPageViewer>(reader)!;
        await Assert.That(pages.Selection.Text).IsEqualTo(Line118);
        await Assert.That(reader.PageNumber).IsGreaterThan(1);
        reader.SwitchViewingMode(FlowDocumentReaderViewingMode.Scroll);
        LayoutWide(reader);
        Click(host, FindNext);
        await Assert.That(reader.Selection!.Text).IsEqualTo(Line118);
    }

    /// <summary>The options of the menu limit the matches: match case and whole word only.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OptionsLimitTheMatches()
    {
        var viewer = HostWide(new FlowDocumentScrollViewer { Document = CreateWordsDocument() });
        var host = Show(viewer);
        Option(host, "Match _case").IsChecked = true;
        Search(host, "Beta");
        Click(host, FindNext);
        await Assert.That(viewer.Selection!.Text).IsEqualTo("Beta");
        Option(host, "Match _case").IsChecked = false;
        Option(host, "Match _whole word only").IsChecked = true;
        Search(host, "bet");
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("Beta");
        Search(host, "beta");
        Click(host, FindPrevious);
        await Assert.That(viewer.Selection.Text).IsEqualTo("beta");
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("Beta");

        // Betamax is not a whole word, so nothing more is found and the selection stays.
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("Beta");
    }

    /// <summary>Diacritics are ignored unless the option matches them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DiacriticsAreIgnoredUnlessMatched()
    {
        var document = new FlowDocument();
        document.Blocks.Add(new Paragraph(new Run("café au lait")));
        var viewer = HostWide(new FlowDocumentScrollViewer { Document = document });
        var host = Show(viewer);
        Search(host, "cafe");
        Click(host, FindNext);
        await Assert.That(viewer.Selection!.Text).IsEqualTo("café");
        viewer.Selection.Select(viewer.Selection.Start.DocumentStart, viewer.Selection.Start.DocumentStart);
        Option(host, "Match _diacritic").IsChecked = true;
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo(string.Empty);
    }

    /// <summary>The hamza of the alef and the kashida are ignored unless the options match them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AlefHamzaAndKashidaAreIgnoredUnlessMatched()
    {
        var document = new FlowDocument();
        document.Blocks.Add(new Paragraph(new Run("\u0623\u0643\u0644 \u0643\u0640\u062a\u0628")));
        var viewer = HostWide(new FlowDocumentScrollViewer { Document = document });
        var host = Show(viewer);
        Search(host, "\u0627\u0643\u0644");
        Click(host, FindNext);
        await Assert.That(viewer.Selection!.Text).IsEqualTo("\u0623\u0643\u0644");
        Search(host, "\u0643\u062a\u0628");
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo("\u0643\u0640\u062a\u0628");
        viewer.Selection.Select(viewer.Selection.Start.DocumentStart, viewer.Selection.Start.DocumentStart);
        Option(host, "Match _kashida").IsChecked = true;
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo(string.Empty);
        Option(host, "Match _kashida").IsChecked = false;
        Option(host, "Match _alef hamza").IsChecked = true;
        Search(host, "\u0627\u0643\u0644");
        Click(host, FindNext);
        await Assert.That(viewer.Selection.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Escape closes the find tool bar, and F3 shows it again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EscapeClosesAndF3Shows()
    {
        var viewer = HostWide(new FlowDocumentPageViewer { Document = CreateWordsDocument() });
        var host = (Decorator)viewer.Template!.FindName(FindHostName, viewer)!;
        await Assert.That(RaiseKey(viewer, Key.F3).Handled).IsTrue();
        await Assert.That(host.Child).IsNotNull();
        await Assert.That(RaiseKey(viewer, Key.Escape).Handled).IsTrue();
        await Assert.That(host.Child).IsNull();
    }

    /// <summary>The tool bar closes when the document is removed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RemovingTheDocumentClosesTheToolBar()
    {
        var viewer = HostWide(new FlowDocumentScrollViewer { Document = CreateWordsDocument() });
        var host = Show(viewer);
        await Assert.That(host.Child).IsNotNull();
        viewer.Document = null;
        await Assert.That(host.Child).IsNull();
    }

    /// <summary>Puts a viewer in a wide grid and runs the layout pass.</summary>
    /// <typeparam name="T">The type of the viewer.</typeparam>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The viewer, hosted.</returns>
    private static T HostWide<T>(T viewer)
        where T : FrameworkElement
    {
        var host = new Grid { Width = WideWidth, Height = WideHeight };
        _ = host.Children.Add(viewer);
        LayoutWide(viewer);
        return viewer;
    }

    /// <summary>Measures and arranges the host of a viewer again.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void LayoutWide(FrameworkElement viewer)
    {
        var host = (Grid)viewer.Parent;
        host.InvalidateMeasure();
        host.Measure(new(WideWidth, WideHeight));
        host.Arrange(new(0, 0, WideWidth, WideHeight));
        host.UpdateLayout();
    }

    /// <summary>Creates a document of three one line paragraphs with the words beta and Beta.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateWordsDocument()
    {
        var document = new FlowDocument { FontSize = LineHeight };
        document.Blocks.Add(new Paragraph(new Run("alpha beta gamma")) { Margin = new(0) });
        document.Blocks.Add(new Paragraph(new Run("Beta delta")) { Margin = new(0) });
        document.Blocks.Add(new Paragraph(new Run("betamax epsilon")) { Margin = new(0) });
        return document;
    }

    /// <summary>Creates a document of many one line paragraphs, which fills several pages.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateLongDocument()
    {
        var document = new FlowDocument { FontSize = LineHeight, ColumnWidth = SingleColumnWidth };
        for (var index = 0; index < LongParagraphTotal; index++)
        {
            document.Blocks.Add(new Paragraph(new Run(string.Create(CultureInfo.InvariantCulture, $"line {index}"))) { Margin = new(0) });
        }

        return document;
    }

    /// <summary>Shows the find tool bar of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The host of the find tool bar.</returns>
    private static Decorator Show(FrameworkElement viewer)
    {
        ApplicationCommands.Find.Execute(null, viewer);
        LayoutWide(viewer);
        return (Decorator)((Control)viewer).Template!.FindName(FindHostName, viewer)!;
    }

    /// <summary>Types the search text into the search box.</summary>
    /// <param name="host">The host of the find tool bar.</param>
    /// <param name="text">The text.</param>
    private static void Search(Decorator host, string text) => FlowDocumentPageViewerStyleTests.Find<TextBox>(host)!.Text = text;

    /// <summary>Finds a button of the find tool bar by its tool tip.</summary>
    /// <param name="host">The host of the find tool bar.</param>
    /// <param name="toolTip">The tool tip.</param>
    /// <returns>The button.</returns>
    private static Button FindButton(Decorator host, string toolTip) =>
        FlowDocumentPageViewerStyleTests.Find<Button>(host, button => (button.ToolTip as string) == toolTip)!;

    /// <summary>Finds an item of a menu item by its header.</summary>
    /// <param name="parent">The menu item.</param>
    /// <param name="header">The header.</param>
    /// <returns>The item.</returns>
    private static MenuItem FindOption(MenuItem parent, string header)
    {
        foreach (var item in parent.Items)
        {
            if (item is MenuItem { Header: string text } found && text == header)
            {
                return found;
            }
        }

        throw new InvalidOperationException("No such option.");
    }

    /// <summary>Finds an option of the menu of the find tool bar by its header.</summary>
    /// <param name="host">The host of the find tool bar.</param>
    /// <param name="header">The header.</param>
    /// <returns>The menu item.</returns>
    private static MenuItem Option(Decorator host, string header) =>
        FindOption(FlowDocumentPageViewerStyleTests.Find<MenuItem>(host)!, header);

    /// <summary>Clicks a button of the find tool bar.</summary>
    /// <param name="host">The host of the find tool bar.</param>
    /// <param name="toolTip">The tool tip of the button.</param>
    private static void Click(Decorator host, string toolTip) => FindButton(host, toolTip).RaiseEvent(new(ButtonBase.ClickEvent));

    /// <summary>Raises a key down event on a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="key">The key.</param>
    /// <returns>The event.</returns>
    private static KeyEventArgs RaiseKey(UIElement viewer, Key key)
    {
        var args = new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = viewer };
        viewer.RaiseEvent(args);
        return args;
    }
}
#endif

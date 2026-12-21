// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Compares the patterns that peers of text controls and of items controls list with the table of patterns that WPF lists (docs/automation-text-pattern.md).</summary>
[NotInParallel]
public sealed class AutomationPeerPatternTableTests
{
    /// <summary>The size of the space a viewer is laid out in.</summary>
    private const double ViewerSize = 300;

    /// <summary>The patterns that the table covers; the synchronized input pattern of every element peer is covered by <see cref="SynchronizedInputTests"/>.</summary>
    private static readonly PatternInterface[] Patterns =
    [
        PatternInterface.Invoke,
        PatternInterface.Selection,
        PatternInterface.Value,
        PatternInterface.RangeValue,
        PatternInterface.Scroll,
        PatternInterface.ScrollItem,
        PatternInterface.ExpandCollapse,
        PatternInterface.Grid,
        PatternInterface.GridItem,
        PatternInterface.MultipleView,
        PatternInterface.SelectionItem,
        PatternInterface.Table,
        PatternInterface.TableItem,
        PatternInterface.Text,
        PatternInterface.Toggle,
        PatternInterface.Transform,
        PatternInterface.ItemContainer,
        PatternInterface.VirtualizedItem,
    ];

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

    /// <summary>The text controls list the patterns of WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextControlsListTheirPatterns()
    {
        await Assert.That(Listed(new TextBox())).IsEqualTo("Value Text");
        await Assert.That(Listed(new RichTextBox())).IsEqualTo("Text");
        await Assert.That(Listed(new PasswordBox())).IsEqualTo("Value Text");
        await Assert.That(Listed(new TextBlock())).IsEqualTo("Text");
        await Assert.That(Listed(new FlowDocumentPageViewer { Document = UiaTextTestSupport.Doc(UiaTextTestSupport.Para(new Run("text"))) })).IsEqualTo("Text");
        await Assert.That(Listed(new FlowDocumentReader())).IsEqualTo("MultipleView");
    }

    /// <summary>The simple controls list the patterns of WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SimpleControlsListTheirPatterns()
    {
        await Assert.That(Listed(new Button())).IsEqualTo("Invoke");
        await Assert.That(Listed(new CheckBox())).IsEqualTo("Toggle");
        await Assert.That(Listed(new RadioButton())).IsEqualTo("SelectionItem");
        await Assert.That(Listed(new Slider())).IsEqualTo("RangeValue");
        await Assert.That(Listed(new Expander())).IsEqualTo("ExpandCollapse");
        await Assert.That(Listed(new ComboBox())).IsEqualTo("Selection ExpandCollapse ItemContainer");
        await Assert.That(Listed(new ComboBox { IsEditable = true })).IsEqualTo("Selection Value ExpandCollapse ItemContainer");
    }

    /// <summary>An items control that shows its items in a scroll viewer lists the scroll pattern of the viewer, and the viewer reports its events through the control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemsControlsExposeTheScrollPatternOfTheirViewer()
    {
        var list = new ListBox { ItemsSource = new[] { "one", "two", "three" } };
        _ = new StackPanel().Children.Add(list);
        ItemsLayout.Run(list);
        var peer = UIElementAutomationPeer.CreatePeerForElement(list)!;
        var scroll = peer.GetPattern(PatternInterface.Scroll);

        await Assert.That(scroll).IsAssignableTo<IScrollProvider>();
        await Assert.That(((AutomationPeer)scroll!).EventsSource).IsSameReferenceAs(peer);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new ListBox())!.GetPattern(PatternInterface.Scroll)).IsNull();
    }

    /// <summary>A document viewer lists the scroll pattern of the scroll viewer of its template, and reports its events through the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentViewerExposesTheScrollPatternOfItsViewer()
    {
        var viewer = new DocumentViewer();
        var host = new Grid { Width = ViewerSize, Height = ViewerSize };
        _ = host.Children.Add(viewer);
        host.Measure(new(ViewerSize, ViewerSize));
        host.Arrange(new(0, 0, ViewerSize, ViewerSize));
        var peer = UIElementAutomationPeer.CreatePeerForElement(viewer)!;
        var scroll = peer.GetPattern(PatternInterface.Scroll);

        await Assert.That(scroll).IsAssignableTo<IScrollProvider>();
        await Assert.That(((AutomationPeer)scroll!).EventsSource).IsSameReferenceAs(peer);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DocumentViewer())!.GetPattern(PatternInterface.Scroll)).IsNull();
    }

    /// <summary>A group item whose template holds an expander lists the expand and collapse pattern of that expander, and a group item without one lists none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupItemExposesTheExpandCollapsePatternOfItsExpander()
    {
        var item = new GroupItem { Template = new(typeof(GroupItem)) { VisualTree = new(typeof(Expander)) } };
        _ = item.ApplyTemplate();
        var peer = UIElementAutomationPeer.CreatePeerForElement(item)!;
        var expand = peer.GetPattern(PatternInterface.ExpandCollapse);

        await Assert.That(expand).IsAssignableTo<IExpandCollapseProvider>();
        await Assert.That(((AutomationPeer)expand!).EventsSource).IsSameReferenceAs(peer);
        var provider = (IExpandCollapseProvider)expand;
        await Assert.That(provider.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Collapsed);
        provider.Expand();
        await Assert.That(provider.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Expanded);
        provider.Collapse();
        await Assert.That(provider.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new GroupItem())!.GetPattern(PatternInterface.ExpandCollapse)).IsNull();
    }

    /// <summary>Lists the patterns that the peer of an element offers.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The names of the patterns, in the order of the table.</returns>
    private static string Listed(UIElement element)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(element)!;
        List<string> names = [];
        foreach (var pattern in Patterns)
        {
            if (peer.GetPattern(pattern) is not null)
            {
                names.Add(pattern.ToString());
            }
        }

        return string.Join(' ', names);
    }
}
#endif

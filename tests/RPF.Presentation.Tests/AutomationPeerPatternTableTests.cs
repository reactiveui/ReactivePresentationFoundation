// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Compares the patterns that peers of text controls and of items controls list with the table of patterns that WPF lists (docs/automation-text-pattern.md).</summary>
[NotInParallel]
public sealed class AutomationPeerPatternTableTests
{
    /// <summary>The patterns that the table covers; the synchronized input pattern is not implemented.</summary>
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
        await Assert.That(Listed(new ComboBox())).IsEqualTo("Selection Value ExpandCollapse ItemContainer");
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the keyboard and status bar behavior of <see cref="Hyperlink"/>: Enter follows the link, Space does not, the command decides
/// whether it is enabled, and the pointer asks for the destination to be shown.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class HyperlinkKeyboardTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The width of the text block.</summary>
    private const double HostWidth = 200;

    /// <summary>The address the test links navigate to.</summary>
    private const string LinkAddress = "https://example.com/";

    /// <summary>The address the test links navigate to, as a URI.</summary>
    private static readonly Uri LinkUri = new(LinkAddress);

    /// <summary>A point over the text of the link, after two characters of plain text.</summary>
    private static readonly Point OverLink = new(25, 5);

    /// <summary>A point inside the text block that no character covers.</summary>
    private static readonly Point OverNothing = new(150, 5);

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text metrics and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previous;
    }

    /// <summary>OnKeyDown of WPF: Enter on the focused link raises its click and requests navigation, and the key is handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterOnTheFocusedLinkClicksItAndRequestsNavigation()
    {
        var (_, link) = Create();
        var clicks = 0;
        Uri? requested = null;
        link.Click += (_, _) => clicks++;
        link.RequestNavigate += (_, e) =>
        {
            requested = e.Uri;
            e.Handled = true;
        };
        _ = Keyboard.Focus(link);

        var key = Press(link, Key.Enter);

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(requested).IsEqualTo(LinkUri);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>OnKeyDown of WPF: Space does not follow a link.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpaceDoesNotClickTheLink()
    {
        var (_, link) = Create();
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        _ = Keyboard.Focus(link);

        var key = Press(link, Key.Space);

        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(key.Handled).IsFalse();
    }

    /// <summary>IsEnabledCore of WPF: a link whose command cannot execute is disabled, so it takes no focus and is no tab stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALinkWhoseCommandCannotExecuteIsDisabledAndNoTabStop()
    {
        var (panel, link) = Create();
        link.Command = new RoutedCommand("Probe", typeof(HyperlinkKeyboardTests));
        var before = (Button)panel.Children[0];
        var after = (Button)panel.Children[^1];
        _ = before.Focus();

        _ = Press(Key.Tab);

        await Assert.That(link.IsEnabled).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(after);
    }

    /// <summary>The status bar request of WPF: the pointer entering a link asks the host to show its destination, and leaving it asks to clear the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerOverTheLinkAsksTheHostToShowTheDestination()
    {
        var (panel, link) = Create();
        var block = (TextBlock)panel.Children[1];
        var texts = new List<string>();
        var statusBarEvent = (RoutedEvent)typeof(Hyperlink).GetField("RequestSetStatusBarEvent", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        block.AddHandler(statusBarEvent, new RoutedEventHandler((_, e) => texts.Add((string)e.GetType().GetProperty("Text", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(e)!)));

        block.DispatchPointerMoved(OverLink);
        var entered = string.Join("|", texts);
        block.DispatchPointerMoved(OverNothing);

        await Assert.That(link.IsMouseOver).IsFalse();
        await Assert.That(entered).IsEqualTo(LinkAddress);
        await Assert.That(string.Join("|", texts)).IsEqualTo($"{LinkAddress}|");
    }

    /// <summary>Creates a panel with a stop before and after a text block that has plain text and a link.</summary>
    /// <returns>The panel and the link.</returns>
    private static (StackPanel Panel, Hyperlink Link) Create()
    {
        var link = new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) };
        var block = new TextBlock { FontSize = Em, Width = HostWidth };
        block.Inlines.Add(new Run("ab"));
        block.Inlines.Add(link);
        var panel = new StackPanel { Background = Brushes.Transparent };
        _ = Stack(panel);
        _ = panel.Children.Add(block);
        _ = Stack(panel);
        panel.Measure(new(Surface, Surface));
        panel.Arrange(new(0, 0, Surface, Surface));
        return (panel, link);
    }
}

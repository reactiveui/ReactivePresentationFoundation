// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the mouse over state follows content that moves or appears under a pointer that does not move, after layout.</summary>
[NotInParallel]
public sealed class LayoutHoverSynchronizeTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The size of the layout area of the test elements.</summary>
    private const double Extent = 200;

    /// <summary>A point over the place where the link appears, after the plain text.</summary>
    private static readonly Point OverLink = new(25, 5);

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

    /// <summary>A link that appears under a pointer that does not move takes the mouse over state once layout has run and the input queue is processed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkAppearingUnderAStillPointerIsHovered()
    {
        var (panel, block) = Create();
        block.DispatchPointerMoved(OverLink);
        var link = new Hyperlink(new Run("link"));
        block.Inlines.Add(link);
        await Assert.That(link.IsMouseOver).IsFalse();
        panel.UpdateLayout();
        Pump(block);
        await Assert.That(link.IsMouseOver).IsTrue();
    }

    /// <summary>Content that moves away from under a pointer that does not move loses the mouse over state after layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkMovingAwayFromAStillPointerIsLeft()
    {
        var (panel, block) = Create();
        var link = new Hyperlink(new Run("link"));
        block.Inlines.Add(link);
        panel.UpdateLayout();
        block.DispatchPointerMoved(OverLink);
        await Assert.That(link.IsMouseOver).IsTrue();
        block.Padding = new(Extent, 0, 0, 0);
        panel.UpdateLayout();
        Pump(block);
        await Assert.That(link.IsMouseOver).IsFalse();
    }

    /// <summary>Layout with no pointer over a window does not change any mouse over state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutWithoutAPointerChangesNothing()
    {
        var (panel, block) = Create();
        var link = new Hyperlink(new Run("link"));
        block.Inlines.Add(link);
        panel.UpdateLayout();
        Pump(block);
        await Assert.That(link.IsMouseOver).IsFalse();
    }

    /// <summary>Runs the input work that layout posted.</summary>
    /// <param name="element">The element whose dispatcher runs the work.</param>
    private static void Pump(DispatcherObject element) => element.Dispatcher.Invoke(DispatcherPriority.Input, static () => { });

    /// <summary>Creates a panel with a text block that has plain text, and lays it out.</summary>
    /// <returns>The panel and the text block.</returns>
    private static (StackPanel Panel, TextBlock Block) Create()
    {
        var block = new TextBlock { FontSize = Em, Width = Extent };
        block.Inlines.Add(new Run("ab"));
        var panel = new StackPanel();
        _ = panel.Children.Add(block);
        panel.Measure(new(Extent, Extent));
        panel.Arrange(new(0, 0, Extent, Extent));
        return (panel, block);
    }
}
#endif

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the content elements and visual ancestors of an element that holds the mouse report that the capture is within them.</summary>
[NotInParallel]
public sealed class ContentCaptureWithinTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The size of the layout area of the test elements.</summary>
    private const double Extent = 200;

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
    public void AfterTest()
    {
        _ = Mouse.Capture(null);
        TextServices.Measurer = _previous;
    }

    /// <summary>A content element that holds the mouse sets the capture within state of its content parents, its host and the elements above the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturingContentPublishesCaptureWithinOnTheChain()
    {
        var (panel, block, plain, link) = Create();
        var run = (ContentElement)link.Inlines.FirstInline!;
        _ = Mouse.Capture(run);
        await Assert.That(run.IsMouseCaptured).IsTrue();
        await Assert.That(run.IsMouseCaptureWithin).IsTrue();
        await Assert.That(link.IsMouseCaptureWithin).IsTrue();
        await Assert.That(link.IsMouseCaptured).IsFalse();
        await Assert.That(block.IsMouseCaptureWithin).IsTrue();
        await Assert.That(panel.IsMouseCaptureWithin).IsTrue();
        await Assert.That(plain.IsMouseCaptureWithin).IsFalse();
        _ = Mouse.Capture(null);
        await Assert.That(run.IsMouseCaptureWithin).IsFalse();
        await Assert.That(link.IsMouseCaptureWithin).IsFalse();
        await Assert.That(block.IsMouseCaptureWithin).IsFalse();
        await Assert.That(panel.IsMouseCaptureWithin).IsFalse();
    }

    /// <summary>Moving the capture between two content elements changes the state only where the chains differ, and raises the changed event there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovingTheCaptureChangesOnlyTheDifferingElements()
    {
        var (panel, block, plain, link) = Create();
        var changes = new List<object>();
        panel.IsMouseCaptureWithinChanged += (s, _) => changes.Add(s);
        block.IsMouseCaptureWithinChanged += (s, _) => changes.Add(s);
        plain.IsMouseCaptureWithinChanged += (s, _) => changes.Add(s);
        link.IsMouseCaptureWithinChanged += (s, _) => changes.Add(s);
        _ = Mouse.Capture(plain);
        await Assert.That(changes.Contains(plain)).IsTrue();
        await Assert.That(changes.Contains(block)).IsTrue();
        await Assert.That(changes.Contains(panel)).IsTrue();
        changes.Clear();
        _ = Mouse.Capture(link);
        await Assert.That(plain.IsMouseCaptureWithin).IsFalse();
        await Assert.That(link.IsMouseCaptureWithin).IsTrue();
        await Assert.That(block.IsMouseCaptureWithin).IsTrue();
        await Assert.That(changes.Contains(plain)).IsTrue();
        await Assert.That(changes.Contains(link)).IsTrue();
        await Assert.That(changes.Contains(block)).IsFalse();
        await Assert.That(changes.Contains(panel)).IsFalse();
    }

    /// <summary>A visual element that holds the mouse keeps setting the state of its visual ancestors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturingAVisualElementPublishesCaptureWithinOnItsAncestors()
    {
        var (panel, block, _, _) = Create();
        _ = Mouse.Capture(block);
        await Assert.That(block.IsMouseCaptureWithin).IsTrue();
        await Assert.That(panel.IsMouseCaptureWithin).IsTrue();
        _ = Mouse.Capture(null);
        await Assert.That(panel.IsMouseCaptureWithin).IsFalse();
    }

    /// <summary>Creates a panel with a text block with the plain text and the link, and lays it out.</summary>
    /// <returns>The panel, the text block, the plain run and the link.</returns>
    private static (StackPanel Panel, TextBlock Block, Run Plain, Hyperlink Link) Create()
    {
        var plain = new Run("ab");
        var link = new Hyperlink(new Run("link"));
        var block = new TextBlock { FontSize = Em, Width = Extent };
        block.Inlines.Add(plain);
        block.Inlines.Add(link);
        var panel = new StackPanel();
        _ = panel.Children.Add(block);
        panel.Measure(new(Extent, Extent));
        panel.Arrange(new(0, 0, Extent, Extent));
        return (panel, block, plain, link);
    }
}
#endif

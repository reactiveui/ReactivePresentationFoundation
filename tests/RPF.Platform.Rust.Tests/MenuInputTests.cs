// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wpf.Skia;

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies menus through native packet dispatch and displayed header hit testing.</summary>
[NotInParallel]
public sealed class MenuInputTests
{
    /// <summary>The arranged root extent.</summary>
    private const double Extent = 100;

    /// <summary>The hit coordinate beyond the default check gutter.</summary>
    private const double HeaderHitX = 25;

    /// <summary>The hit coordinate inside the header height.</summary>
    private const double HeaderHitY = 5;

    /// <summary>The native Enter key code.</summary>
    private const uint EnterCode = 3;

    /// <summary>The hit-test point inside the menu header.</summary>
    private static readonly Point Inside = new(HeaderHitX, HeaderHitY);

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions for headless dispatch semantics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previously registered text measurement provider.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies a focusable header visual routes pointer activation to its owning menu item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FocusableHeaderRoutesPointerActivationToMenuItem()
    {
        var header = new Border { Width = Extent, Height = Extent, Focusable = true };
        var item = new MenuItem { Header = header, IsCheckable = true };
        var (root, input) = CreateInput(item);
        var actualHeaderHit = ReferenceEquals(VisualHitTester.HitTest(root, Inside), header);
        var clicks = 0;
        root.AddHandler(MenuItem.ClickEvent, new((_, _) => clicks++));
        input.PointerPressed(Inside);
        var focused = ReferenceEquals(Keyboard.FocusedElement, item);
        input.PointerReleased(Inside);
        var checkedState = item.IsChecked;
        input.Deactivate();
        await Assert.That(actualHeaderHit).IsTrue();
        await Assert.That(focused).IsTrue();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(checkedState).IsTrue();
    }

    /// <summary>Verifies native repeat packets do not duplicate Enter activation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NativeEnterRepeatActivatesLeafOnce()
    {
        var item = new MenuItem { Header = "Open" };
        var (_, input) = CreateInput(item);
        var clicks = 0;
        item.Click += (_, _) => clicks++;
        _ = item.Focus();
        input.Dispatch(new() { Version = 1, Kind = 1, Key = EnterCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = EnterCode, Repeat = 1 });
        input.Deactivate();
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Creates a layout and the real managed native-input dispatcher.</summary>
    /// <param name="item">The interactive item.</param>
    /// <returns>The root and its dispatcher.</returns>
    private static (Grid Root, WindowInputDispatcher Input) CreateInput(MenuItem item)
    {
        var root = new Grid { Width = Extent, Height = Extent };
        _ = root.Children.Add(item);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return (root, new(root));
    }

    /// <summary>Provides deterministic dimensions without native font services.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}

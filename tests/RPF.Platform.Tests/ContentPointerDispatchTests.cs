// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Media;

namespace RPF.Platform.Tests;

/// <summary>Verifies that native pointer packets reach the content elements of a text block the pointer is over, with no focusable element around the text.</summary>
[NotInParallel]
public sealed class ContentPointerDispatchTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The extent of the window root.</summary>
    private const double Extent = 200;

    /// <summary>A point over the text of the link.</summary>
    private static readonly Point OverLink = new(25, 5);

    /// <summary>A point in the text block that no character covers.</summary>
    private static readonly Point OverNothing = new(150, 5);

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>The root the test created, whose pending layout work is finished before the measurer goes away.</summary>
    private Grid? _root;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new Measurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest()
    {
        // A request left in the layout queue of the thread would be measured by the next window that thread shows, without this measurer.
        _root?.UpdateLayout();
        _root = null;
        TextServices.Measurer = _previous;
    }

    /// <summary>Hovering a link in plain text turns it red, and moving off it restores its color, as the theme style says.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HoverTurnsALinkRedWithoutAnyFocusableElement()
    {
        var (_, input, _, link) = Create();
        input.PointerMoved(OverLink);
        var over = link.Foreground;
        var isOver = link.IsMouseOver;
        input.PointerMoved(OverNothing);
        var away = link.Foreground;
        input.Deactivate();
        await Assert.That(isOver).IsTrue();
        await Assert.That(over).IsSameReferenceAs(Brushes.Red);
        await Assert.That(away).IsSameReferenceAs(SystemColors.HotTrackBrush);
    }

    /// <summary>A pointer that leaves the window leaves the content it was over and the elements around it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LeavingTheWindowLeavesTheContent()
    {
        var (root, input, block, link) = Create();
        var events = new List<string>();
        link.MouseLeave += (_, _) => events.Add("link leave");
        block.MouseLeave += (_, _) => events.Add("block leave");
        root.MouseLeave += (_, _) => events.Add("root leave");
        input.PointerMoved(OverLink);
        input.PointerExited();
        var states = (link.IsMouseOver, block.IsMouseOver, root.IsMouseOver);
        var directlyOver = Mouse.DirectlyOver;
        input.Deactivate();
        await Assert.That(states).IsEqualTo((false, false, false));
        await Assert.That(directlyOver).IsNull();
        await Assert.That(string.Join(",", events)).IsEqualTo("link leave,block leave,root leave");
    }

    /// <summary>A press and release on a link click it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressAndReleaseOnALinkClickIt()
    {
        var (_, input, _, link) = Create();
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        input.PointerMoved(OverLink);
        input.PointerPressed(OverLink);
        input.PointerReleased(OverLink);
        input.Deactivate();
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>A release away from the pressed link does not click it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleaseAwayFromTheLinkDoesNotClickIt()
    {
        var (_, input, _, link) = Create();
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        input.PointerMoved(OverLink);
        input.PointerPressed(OverLink);
        input.PointerMoved(OverNothing);
        input.PointerReleased(OverNothing);
        input.Deactivate();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>A wheel turn over text is raised with the content under the pointer as its source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WheelOverTextHasTheContentAsSource()
    {
        var (root, input, _, link) = Create();
        object? source = null;
        root.MouseWheel += (_, e) => source = e.OriginalSource;
        input.DispatchWheel(new() { Version = 1, X = (float)OverLink.X, Y = (float)OverLink.Y, Vertical = 1 });
        input.Deactivate();
        await Assert.That(source is ContentElement).IsTrue();
        await Assert.That(source is Hyperlink or Run).IsTrue();
    }

    /// <summary>Creates a root with a text block with plain text and a link, and a dispatcher for it.</summary>
    /// <returns>The root, the dispatcher, the text block and the link.</returns>
    private (Grid Root, WindowInputDispatcher Input, TextBlock Block, Hyperlink Link) Create()
    {
        var link = new Hyperlink(new Run("link"));
        var block = new TextBlock { FontSize = Em, Width = Extent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        block.Inlines.Add(new Run("ab"));
        block.Inlines.Add(link);
        var root = new Grid();
        _ = root.Children.Add(block);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        _root = root;
        return (root, new(root), block, link);
    }

    /// <summary>Provides deterministic uniform glyph measurements.</summary>
    private sealed class Measurer : ITextShaper, ITextBaselineProvider, ITextDecorationMetricsProvider
    {
        /// <summary>Places the underline below the baseline at one tenth of the font size.</summary>
        private const double UnderlineRatio = 0.1;

        /// <summary>Scales both decoration strokes with the font size.</summary>
        private const double ThicknessRatio = 0.05;

        /// <summary>Places the strike above the baseline.</summary>
        private const double StrikeRatio = -0.3;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize;

        /// <inheritdoc/>
        public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) =>
            new(fontSize * UnderlineRatio, fontSize * ThicknessRatio, fontSize * StrikeRatio, fontSize * ThicknessRatio);

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
        {
            List<TextCluster> result = [];
            for (var index = 0; index < text.Length; index++)
            {
                result.Add(new(index, 1, index * fontSize, fontSize, false));
            }

            return result;
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using RPF.FontOracle;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Checks that single-style text is drawn from the glyph runs of its formatter line, as <c>FormattedText.Draw</c> of WPF does, and that drawing it again reuses them.</summary>
[NotInParallel]
public sealed class FormattedTextPlainLinesTests
{
    /// <summary>The em size of the text.</summary>
    private const double Em = 20;

    /// <summary>The tolerance of one ideal unit.</summary>
    private const double Tolerance = 1.0 / 300;

    /// <summary>Two words.</summary>
    private const string TwoWords = "aaa aaa";

    /// <summary>Two words of the letter of the test font that has an outline.</summary>
    private const string TwoInkedWords = "AAA AAA";

    /// <summary>The horizontal origin of the drawn text.</summary>
    private const double OriginX = 5;

    /// <summary>The vertical origin of the drawn text.</summary>
    private const double OriginY = 7;

    /// <summary>The distance the second origin is moved by.</summary>
    private const double Shift = 11;

    /// <summary>The draws that warm the cache before allocations are counted.</summary>
    private const int WarmUp = 8;

    /// <summary>The draws whose allocations are counted.</summary>
    private const int Draws = 64;

    /// <summary>The commands one draw may record at most, which sizes the command list of the recorder beforehand.</summary>
    private const int CommandsPerDraw = 8;

    /// <summary>The number of draws of a test that draws twice.</summary>
    private const int TwoDraws = 2;

    /// <summary>The number of draws of a test that draws three times.</summary>
    private const int ThreeDraws = 3;

    /// <summary>The display scale of the scaled text.</summary>
    private const double DoubleScale = 2;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Removes the registered measurer, so that the managed font file shaper is used.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = null;
    }

    /// <summary>Restores the registered measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Plain text records the glyph run of its formatter line, not a text command, at the baseline of the line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainTextIsDrawnAsTheGlyphRunOfItsFormatterLine()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);
        var textCommands = CountTextCommands(recorder);
        var baseline = text.Baseline;
        var width = text.WidthIncludingTrailingWhitespace;

        await Assert.That(textCommands).IsEqualTo(0);
        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(runs[0].BaselineOrigin.X).IsEqualTo(OriginX).Within(Tolerance);
        await Assert.That(runs[0].BaselineOrigin.Y).IsEqualTo(OriginY + baseline).Within(Tolerance);
        await Assert.That(runs[0].ComputeAlignmentBox().Width).IsEqualTo(width).Within(Tolerance);
    }

    /// <summary>Plain right-to-left text ends at the origin, as a line formatted with a paragraph width of zero does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainRightToLeftTextEndsAtTheOrigin()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        text.FlowDirection = FlowDirection.RightToLeft;
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);
        var textCommands = CountTextCommands(recorder);
        var right = runs.Count == 1 ? runs[0].BaselineOrigin.X + runs[0].ComputeAlignmentBox().Right : double.NaN;

        await Assert.That(textCommands).IsEqualTo(0);
        await Assert.That(runs.Count).IsEqualTo(1);
        await Assert.That(right).IsEqualTo(OriginX).Within(Tolerance);
    }

    /// <summary>Text whose shaping options force the left-to-right direction the formatter resolves anyway is drawn from its formatter line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForcedLeftToRightTextIsDrawnFromItsFormatterLine()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        text.ShapingOptions = new(false, null);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);
        var textCommands = CountTextCommands(recorder);

        await Assert.That(textCommands).IsEqualTo(0);
        await Assert.That(runs.Count).IsEqualTo(1);
    }

    /// <summary>Text whose shaping options force the right-to-left direction keeps the layout of the measurer, which the formatter does not reproduce.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForcedRightToLeftTextKeepsTheMeasurerLayout()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        text.ShapingOptions = new(true, null);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);
        var textCommands = CountTextCommands(recorder);

        await Assert.That(textCommands).IsEqualTo(1);
        await Assert.That(runs.Count).IsEqualTo(0);
    }

    /// <summary>Drawing the same text at the same origin again reuses the glyph runs of the first draw.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingAgainReusesTheGlyphRuns()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        recorder.DrawText(text, new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);

        await Assert.That(runs.Count).IsEqualTo(TwoDraws);
        await Assert.That(ReferenceEquals(runs[0], runs[1])).IsTrue();
    }

    /// <summary>Drawing at another origin moves the glyph runs by the distance between the origins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingAtAnotherOriginMovesTheGlyphRuns()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        recorder.DrawText(text, new(OriginX + Shift, OriginY + Shift));
        recorder.DrawText(text, new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);

        await Assert.That(runs.Count).IsEqualTo(ThreeDraws);
        await Assert.That(runs[1].BaselineOrigin.X - runs[0].BaselineOrigin.X).IsEqualTo(Shift).Within(Tolerance);
        await Assert.That(runs[1].BaselineOrigin.Y - runs[0].BaselineOrigin.Y).IsEqualTo(Shift).Within(Tolerance);
        await Assert.That(runs[2].BaselineOrigin).IsEqualTo(runs[0].BaselineOrigin);
    }

    /// <summary>A change of a property of the text draws new glyph runs with the changed property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheTextDrawsNewGlyphRuns()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        text.SetForegroundBrush(Brushes.Red);
        recorder.DrawText(text, new(OriginX, OriginY));
        text.PixelsPerDip = DoubleScale;
        recorder.DrawText(text, new(OriginX, OriginY));
        var commands = GetGlyphCommands(recorder);

        await Assert.That(commands.Count).IsEqualTo(ThreeDraws);
        await Assert.That(commands[0].Brush).IsEqualTo(Brushes.Black);
        await Assert.That(commands[1].Brush).IsEqualTo(Brushes.Red);
        await Assert.That(ReferenceEquals(commands[0].GlyphRun, commands[1].GlyphRun)).IsFalse();
        await Assert.That(commands[2].GlyphRun!.PixelsPerDip).IsEqualTo((float)DoubleScale);
    }

    /// <summary>The steady-state draw of the same text into a recorder whose command list has room allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingTheSameTextAgainAllocatesNothing()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        using var recorder = new DrawingRecorder();
        _ = ((List<DrawCommand>)recorder.Commands).EnsureCapacity((WarmUp + Draws) * CommandsPerDraw);
        Point origin = new(OriginX, OriginY);
        for (var index = 0; index < WarmUp; index++)
        {
            recorder.DrawText(text, origin);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Draws; index++)
        {
            recorder.DrawText(text, origin);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Plain text recorded into a drawing group becomes a glyph run drawing, as the drawing group of WPF records <c>DrawGlyphRun</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainTextInADrawingGroupIsAGlyphRunDrawing()
    {
        using var scope = CreateScope();
        var text = Create(TwoWords);
        DrawingGroup group = new();
        using (var context = group.Open())
        {
            context.DrawText(text, new(OriginX, OriginY));
        }

        var drawing = FindGlyphRunDrawing(group);

        await Assert.That(drawing).IsNotNull();
        await Assert.That(drawing!.ForegroundBrush).IsEqualTo(Brushes.Black);
        await Assert.That(drawing.GlyphRun!.BaselineOrigin.X).IsEqualTo(OriginX).Within(Tolerance);
    }

    /// <summary>A point between the words of drawn text hits the visual, since WPF hit tests a glyph run by its ink box, not its outlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointBetweenTheWordsHitsTheText()
    {
        using var scope = CreateScope();
        var text = Create(TwoInkedWords);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawText(text, new(0, 0));
        }

        var ink = text.Height + text.OverhangAfter - (text.Extent * Half);
        var hit = VisualTreeHelper.HitTest(visual, new(text.Width * Half, ink));

        await Assert.That(hit).IsNotNull();
    }

    /// <summary>The text records the frozen outlines its glyph run shares from the first drawing, since it keeps the commands that drew its lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawnGlyphsShareTheFrozenOutlinesOfTheirRun()
    {
        using var scope = CreateScope();
        var text = Create(TwoInkedWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        var commands = GetGlyphCommands(recorder);

        await Assert.That(commands.Count).IsEqualTo(1);
        var drawn = commands[0].Geometry;
        await Assert.That(drawn.IsFrozen).IsTrue();
        await Assert.That(commands[0].GlyphRun!.GetDrawingGeometry(kept: false)).IsSameReferenceAs(drawn);
    }

    /// <summary>Recording text into a visual, and hit testing it, does not outline its glyphs: the recorded outlines are built when they are first read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecordingTextLeavesItsOutlinesUnbuilt()
    {
        using var scope = CreateScope();
        var text = Create(TwoInkedWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(0, 0));
        var drawn = GetGlyphCommands(recorder)[0].Geometry as StreamGeometry;
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawText(text, new(0, 0));
        }

        var hit = VisualTreeHelper.HitTest(visual, new(text.Width * Half, text.Height + text.OverhangAfter - (text.Extent * Half)));
        var deferredAfterDrawing = drawn!.IsDeferred;
        var bounds = drawn.Bounds;

        await Assert.That(hit).IsNotNull();
        await Assert.That(deferredAfterDrawing).IsTrue();
        await Assert.That(drawn.IsDeferred).IsFalse();
        await Assert.That(bounds.IsEmpty).IsFalse();
        await Assert.That(drawn.FillRule).IsEqualTo(FillRule.Nonzero);
    }

    /// <summary>A copy of the drawn geometry of a run, made before its outlines are built, builds the same outlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACopyOfUnbuiltOutlinesBuildsTheSameOutlines()
    {
        using var scope = CreateScope();
        using var recorder = new DrawingRecorder();
        recorder.DrawText(Create(TwoInkedWords), new(OriginX, OriginY));
        var drawn = (StreamGeometry)GetGlyphCommands(recorder)[0].Geometry;
        var copy = drawn.Clone();
        var frozenCopy = drawn.GetAsFrozen();
        var copyBounds = copy.Bounds;
        var drawnBounds = drawn.Bounds;

        await Assert.That(copyBounds).IsEqualTo(drawnBounds);
        await Assert.That(((Geometry)frozenCopy).Bounds).IsEqualTo(drawnBounds);
        await Assert.That(copy.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(copy.IsFrozen).IsFalse();
    }

    /// <summary>Texts drawn at one baseline share the frozen guidelines of their lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextsDrawnAtOneBaselineShareFrozenGuidelines()
    {
        using var scope = CreateScope();
        using var first = new DrawingRecorder();
        first.DrawText(Create(TwoInkedWords), new(OriginX, OriginY));
        using var second = new DrawingRecorder();
        second.DrawText(Create(TwoInkedWords), new(OriginX, OriginY));
        var firstGuidelines = GetGuidelines(first);
        var secondGuidelines = GetGuidelines(second);

        await Assert.That(firstGuidelines).IsNotNull();
        await Assert.That(firstGuidelines!.IsFrozen).IsTrue();
        await Assert.That(secondGuidelines).IsSameReferenceAs(firstGuidelines);
    }

    /// <summary>The drawn outlines cover the outlines of the run, and the geometry of the text has those outlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawnGlyphsCoverTheOutlinesOfTheirRun()
    {
        using var scope = CreateScope();
        var text = Create(TwoInkedWords);
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(OriginX, OriginY));
        var command = GetGlyphCommands(recorder)[0];
        var outline = command.GlyphRun!.BuildGeometry().Bounds;
        var drawn = command.Geometry.Bounds;
        var built = text.BuildGeometry(new(OriginX, OriginY)).Bounds;

        await Assert.That(drawn.Left).IsEqualTo(outline.Left).Within(Tolerance);
        await Assert.That(drawn.Top).IsEqualTo(outline.Top).Within(Tolerance);
        await Assert.That(drawn.Right).IsEqualTo(outline.Right).Within(Tolerance);
        await Assert.That(drawn.Bottom).IsEqualTo(outline.Bottom).Within(Tolerance);
        await Assert.That(built).IsEqualTo(outline);
    }

    /// <summary>The formatter draws an ordinary tab as one space advanced to the next stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawsTabAsOneAdvancedSpace()
    {
        const int expectedRuns = 3;
        const int tabStop = 80;
        const int firstAdvance = 12;
        const int last = 2;
        using var scope = CreateScope();
        using var recorder = new DrawingRecorder();
        recorder.DrawText(Create("A\tA"), new(OriginX, OriginY));
        var runs = GetGlyphRuns(recorder);
        await Assert.That(runs.Count).IsEqualTo(expectedRuns);
        var space = runs[1];
        await Assert.That(space.Characters.Count).IsEqualTo(1);
        await Assert.That(space.Characters[0]).IsEqualTo(' ');
        await Assert.That(space.GlyphIndices[0]).IsEqualTo(space.GlyphTypeface.CharacterToGlyphMap[' ']);
        await Assert.That(space.BaselineOrigin.X).IsEqualTo(OriginX + firstAdvance).Within(Tolerance);
        await Assert.That(space.AdvanceWidths[0]).IsEqualTo((double)(tabStop - firstAdvance)).Within(Tolerance);
        await Assert.That(runs[last].BaselineOrigin.X).IsEqualTo(OriginX + tabStop).Within(Tolerance);
    }

    /// <summary>Nominal drawings retain a style's initial spaces, while full shaping exposes the boundary and zero offsets.</summary>
    /// <param name="lineHeight">A nondefault line height requests full formatting.</param>
    /// <param name="expected">The expected number of drawing runs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 2)]
    [Arguments(24, 3)]
    public async Task PreservesLeadingSpaceInSimpleDrawing(double lineHeight, int expected)
    {
        using var scope = CreateScope();
        using var recorder = new DrawingRecorder();
        var text = Create("A B");
        text.SetForegroundBrush(Brushes.Red, 0, 1);
        text.LineHeight = lineHeight;
        recorder.DrawText(text, default);
        var runs = GetGlyphRuns(recorder);
        await Assert.That(runs.Count).IsEqualTo(expected);
        await Assert.That(runs[1].Characters[0]).IsEqualTo(' ');
        if (lineHeight == 0)
        {
            await Assert.That(runs[1].Characters[1]).IsEqualTo('B');
            await Assert.That(runs[1].GlyphOffsets).IsNull();
        }
        else
        {
            await Assert.That(runs[1].Characters.Count).IsEqualTo(1);
            await Assert.That(runs[1].GlyphOffsets.Count).IsEqualTo(1);
            await Assert.That(runs[1].GlyphOffsets[0]).IsEqualTo(default(Point));
        }
    }

    /// <summary>Finds the first glyph run drawing in a drawing tree.</summary>
    /// <param name="group">The root group.</param>
    /// <returns>The drawing, or null.</returns>
    private static GlyphRunDrawing? FindGlyphRunDrawing(DrawingGroup group)
    {
        for (var index = 0; index < group.Children.Count; index++)
        {
            var found = group.Children[index] switch
            {
                GlyphRunDrawing drawing => drawing,
                DrawingGroup child => FindGlyphRunDrawing(child),
                _ => null,
            };
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the glyph run commands a recorder holds.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The commands in drawing order.</returns>
    private static List<GeometryDrawCommand> GetGlyphCommands(DrawingRecorder recorder)
    {
        List<GeometryDrawCommand> commands = [];
        for (var index = 0; index < recorder.Commands.Count; index++)
        {
            if (recorder.Commands[index] is GeometryDrawCommand { GlyphRun: not null } command)
            {
                commands.Add(command);
            }
        }

        return commands;
    }

    /// <summary>Gets the guidelines of the first guideline scope a recorder recorded.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The guidelines, or null.</returns>
    private static GuidelineSet? GetGuidelines(DrawingRecorder recorder)
    {
        var commands = recorder.Commands;
        for (var index = 0; index < commands.Count; index++)
        {
            if (commands[index] is TransformDrawCommand { Guidelines: { } guidelines })
            {
                return guidelines;
            }
        }

        return null;
    }

    /// <summary>Gets the glyph runs a recorder holds.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The glyph runs in drawing order.</returns>
    private static List<GlyphRun> GetGlyphRuns(DrawingRecorder recorder)
    {
        var commands = GetGlyphCommands(recorder);
        List<GlyphRun> runs = [with(capacity: commands.Count)];
        for (var index = 0; index < commands.Count; index++)
        {
            runs.Add(commands[index].GlyphRun!);
        }

        return runs;
    }

    /// <summary>Counts the text commands a recorder holds.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The number of commands that draw formatted text with the layout of the renderer.</returns>
    private static int CountTextCommands(DrawingRecorder recorder)
    {
        var count = 0;
        for (var index = 0; index < recorder.Commands.Count; index++)
        {
            if (recorder.Commands[index] is FormattedTextDrawCommand)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Creates the font directory with the primary family.</summary>
    /// <returns>The active scope.</returns>
    private static SystemFontScope CreateScope()
    {
        var scope = SystemFontScope.CreateEmpty();
        scope.Write("alpha.ttf", ControlledTrueTypeFont.CreateSystemFace(SystemFontScope.Alpha, SystemFontScope.RegularFace, SystemFontScope.Regular, italic: false));
        SystemFontCatalog.UseDirectories([scope.Folder]);
        return scope;
    }

    /// <summary>Creates a formatted text in the primary family.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create(string text) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new(SystemFontScope.Alpha), Em, Brushes.Black);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native first-line indentation geometry through public document pointers.</summary>
[NotInParallel]
public sealed class RichTextBoxTextIndentLayoutTests
{
    /// <summary>Defines the test word.</summary>
    private const string TestWord = "alpha";

    /// <summary>Defines the native coordinate comparison tolerance.</summary>
    private const double GeometryTolerance = 0.01;

    /// <summary>Defines the document font size.</summary>
    private const double DocumentFontSize = 16;

    /// <summary>Defines the signed indentation used for relative geometry.</summary>
    private const double Indentation = 20;

    /// <summary>Defines the fixed editor width.</summary>
    private const double EditorWidth = 240;

    /// <summary>Defines the fixed editor height.</summary>
    private const double EditorHeight = 300;

#if !NATIVE_WPF
    /// <summary>Stores the text service restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic document text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Checks alignment within the indented first-line region.</summary>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <param name="factor">The native fraction of the indentation affecting the first glyph.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(TextAlignment.Left, 1D)]
    [Arguments(TextAlignment.Center, 0.5D)]
    [Arguments(TextAlignment.Right, 0D)]
    [Arguments(TextAlignment.Justify, 1D)]
    public async Task AppliesOnlyToFirstLineAndRestartsAtParagraph(TextAlignment alignment, double factor)
    {
        var baseline = await Capture(0, alignment);
        foreach (var indent in new[] { -Indentation, Indentation })
        {
            var actual = await Capture(indent, alignment);
            await Assert.That(Math.Abs(actual.First.X - baseline.First.X - (indent * factor))).IsLessThan(GeometryTolerance);
            await Assert.That(Math.Abs(actual.Continuation.X - baseline.Continuation.X)).IsLessThan(GeometryTolerance);
            await Assert.That(Math.Abs(actual.Next.X - baseline.Next.X - (indent * factor))).IsLessThan(GeometryTolerance);
            await Assert.That(Math.Abs(actual.Empty.X - baseline.Empty.X - (indent * factor))).IsLessThan(GeometryTolerance);
            await Assert.That(actual.WarmFirst).IsEqualTo(actual.First);
        }
    }

    /// <summary>Preserves overflowing indentation without inserting an initial empty line.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreservesOversizedFirstLineOrigin()
    {
        var baseline = await Capture(0, TextAlignment.Left);
        var actual = await Capture(EditorWidth + EditorWidth, TextAlignment.Left);
        await Assert.That(Math.Abs(actual.First.X - baseline.First.X - EditorWidth - EditorWidth)).IsLessThan(GeometryTolerance);
        await Assert.That(actual.First.Y).IsEqualTo(baseline.First.Y);
        await Assert.That(actual.Continuation.X).IsEqualTo(baseline.Continuation.X);
    }

    /// <summary>Keeps later layout passes from translating glyphs in an already published layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphTranslationDoesNotAccumulateAcrossLayoutPasses()
    {
        var positions = await OnLayoutThread(static () =>
        {
            Run run = new(TestWord);
            Paragraph paragraph = new(run) { Margin = new(Indentation), TextAlignment = TextAlignment.Center };
            RichTextBox editor = new(new FlowDocument(paragraph) { FontSize = DocumentFontSize }) { Width = EditorWidth, Height = EditorHeight };
            Layout(editor);
            var first = run.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            editor.Width = EditorWidth + Indentation;
            Layout(editor);
            var wider = run.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            editor.Width = EditorWidth;
            Layout(editor);
            return (First: first, Wider: wider, Restored: run.ContentStart.GetCharacterRect(LogicalDirection.Forward));
        });
        await Assert.That(positions.Wider.X).IsGreaterThan(positions.First.X);
        await Assert.That(positions.Restored).IsEqualTo(positions.First);
    }

    /// <summary>Keeps naturally wrapped lines and embedded controls outside first-line indentation.</summary>
    /// <param name="longToken">Whether the content has no word-break opportunities.</param>
    /// <param name="embedded">Whether the paragraph starts with an inline control.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task IndentsNaturalWrappingAndInlineControls(bool longToken, bool embedded)
    {
        var baseline = await OnLayoutThread(() => CaptureWrapping(0, longToken, embedded));
        foreach (var indent in new[] { -Indentation, Indentation })
        {
            var actual = await OnLayoutThread(() => CaptureWrapping(indent, longToken, embedded));
            await Assert.That(Math.Abs(actual.First.X - baseline.First.X - indent)).IsLessThan(GeometryTolerance);
            await Assert.That(actual.Wrapped.Y).IsGreaterThan(actual.First.Y);
            await Assert.That(Math.Abs(actual.Wrapped.X - baseline.Wrapped.X)).IsLessThan(GeometryTolerance);
            await Assert.That(Math.Abs(actual.Explicit.X - baseline.Explicit.X)).IsLessThan(GeometryTolerance);
        }
    }

    /// <summary>Captures natural word or grapheme wrapping with an optional embedded control.</summary>
    /// <param name="indent">The first-line indentation.</param>
    /// <param name="longToken">Whether to omit word-break opportunities.</param>
    /// <param name="embedded">Whether to prepend a fixed-size inline control.</param>
    /// <returns>The first and continuation origins.</returns>
    private static WrappingGeometry CaptureWrapping(double indent, bool longToken, bool embedded)
    {
        const int Repetitions = 40;
        Run text = new(string.Concat(Enumerable.Repeat(longToken ? TestWord : "alpha ", Repetitions)));
        Paragraph paragraph = new() { TextIndent = indent, Margin = new(0) };
        InlineUIContainer? container = null;
        if (embedded)
        {
            container = new(new Border { Width = DocumentFontSize, Height = DocumentFontSize });
            paragraph.Inlines.Add(container);
        }

        paragraph.Inlines.Add(text);
        paragraph.Inlines.Add(new LineBreak());
        Run continued = new("end");
        paragraph.Inlines.Add(continued);
        RichTextBox editor = new(new FlowDocument(paragraph) { FontSize = DocumentFontSize })
        {
            Width = EditorWidth,
            Height = EditorHeight,
            Padding = new(0),
            BorderThickness = new(0),
        };
        Layout(editor);
        var first = container?.ContentStart ?? text.ContentStart;
        var wrapped = text.ContentStart.GetLineStartPosition(1)!;
        return new(first.GetCharacterRect(LogicalDirection.Forward), wrapped.GetCharacterRect(LogicalDirection.Forward), continued.ContentStart.GetCharacterRect(LogicalDirection.Forward));
    }

    /// <summary>Captures arranged geometry on a dedicated native-compatible STA thread.</summary>
    /// <param name="indent">The first-line indentation.</param>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <returns>The public pointer geometry.</returns>
    private static Task<Geometry> Capture(double indent, TextAlignment alignment) => OnLayoutThread(() => CaptureCore(indent, alignment));

    /// <summary>Runs native-compatible geometry capture on an STA thread.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="capture">The geometry operation.</param>
    /// <returns>The captured result.</returns>
    private static Task<T> OnLayoutThread<T>(Func<T> capture)
    {
        TaskCompletionSource<T> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new(() =>
        {
            try
            {
                completion.SetResult(capture());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>Builds independent explicit-break, following-paragraph and empty-paragraph samples.</summary>
    /// <param name="indent">The first-line indentation.</param>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <returns>The arranged geometry.</returns>
    private static Geometry CaptureCore(double indent, TextAlignment alignment)
    {
        Run first = new(TestWord);
        Run continuation = new("second");
        Paragraph paragraph = new() { TextAlignment = alignment, TextIndent = indent, Margin = new(0) };
        paragraph.Inlines.Add(first);
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(continuation);
        Paragraph next = new(new Run(TestWord)) { TextAlignment = alignment, TextIndent = indent, Margin = new(0) };
        Paragraph empty = new() { TextAlignment = alignment, TextIndent = indent, Margin = new(0) };
        FlowDocument document = new() { FontSize = DocumentFontSize };
        document.Blocks.Add(paragraph);
        document.Blocks.Add(next);
        document.Blocks.Add(empty);
        RichTextBox editor = new(document) { Width = EditorWidth, Height = EditorHeight, Padding = new(0), BorderThickness = new(0) };
        Layout(editor);
        var initial = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var continued = continuation.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var following = next.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var blank = empty.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        paragraph.TextIndent = 0;
        Layout(editor);
        paragraph.TextIndent = indent;
        Layout(editor);
        return new(initial, continued, following, blank, first.ContentStart.GetCharacterRect(LogicalDirection.Forward));
    }

    /// <summary>Measures and arranges the fixed viewport.</summary>
    /// <param name="editor">The editor.</param>
    private static void Layout(RichTextBox editor)
    {
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        editor.UpdateLayout();
    }

    /// <summary>Stores public native-comparable geometry.</summary>
    /// <param name="First">The first visual line.</param>
    /// <param name="Continuation">The explicit continuation.</param>
    /// <param name="Next">The following paragraph.</param>
    /// <param name="Empty">The empty paragraph.</param>
    /// <param name="WarmFirst">The first glyph after warm mutation.</param>
    private sealed record Geometry(Rect First, Rect Continuation, Rect Next, Rect Empty, Rect WarmFirst);

    /// <summary>Stores first-line, natural-wrap and explicit-break geometry.</summary>
    /// <param name="First">The first-line origin.</param>
    /// <param name="Wrapped">The next natural line origin.</param>
    /// <param name="Explicit">The explicit continuation origin.</param>
    private sealed record WrappingGeometry(Rect First, Rect Wrapped, Rect Explicit);
}

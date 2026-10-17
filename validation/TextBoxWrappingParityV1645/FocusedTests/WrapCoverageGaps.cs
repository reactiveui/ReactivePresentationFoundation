using System.Windows.Input;

namespace RPF.Presentation.Tests;

[NotInParallel]
public sealed class WrapCoverageGaps
{
    private ITextMeasurer? _previous;

    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new FixedMeasurer();
    }

    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    [Test]
    public async Task OverflowPolicyKeepsLongWordsAndCompletesWhitespaceTerminatedParagraphs()
    {
        // Arrange before assigning text so an overflowing word cannot enlarge the viewport.
        var box = new TextBox { FontSize = 10, TextWrapping = TextWrapping.WrapWithOverflow };
        box.Measure(new(38, 100));
        box.Arrange(new(0, 0, 38, 100));
        box.Text = "abcdef x ";
        using (var drawing = new DrawingContext())
        {
            box.RenderDrawing(drawing);
            var lines = drawing.Commands.OfType<TextDrawCommand>().ToArray();
            await Assert.That(lines.Length).IsEqualTo(2);
            await Assert.That(lines[0].Text).IsEqualTo("abcdef ");
            await Assert.That(lines[0].Origin).IsEqualTo(new Point(4, 4));
            await Assert.That(lines[1].Text).IsEqualTo("x ");
            await Assert.That(lines[1].Origin).IsEqualTo(new Point(4, 18));
        }

        box.CaretIndex = 0;
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(7);
        Press(box, Key.Down);
        Press(box, Key.Home);
        await Assert.That(box.CaretIndex).IsEqualTo(7);
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(9);

        // The final whitespace itself exceeds the viewport: no extra empty visual line.
        box = new TextBox { FontSize = 10, TextWrapping = TextWrapping.WrapWithOverflow };
        box.Measure(new(18, 100));
        box.Arrange(new(0, 0, 18, 100));
        box.Text = "abcdef \nx ";
        using (var drawing = new DrawingContext())
        {
            box.RenderDrawing(drawing);
            var lines = drawing.Commands.OfType<TextDrawCommand>().ToArray();
            await Assert.That(lines.Length).IsEqualTo(2);
            await Assert.That(lines[0].Text).IsEqualTo("abcdef ");
            await Assert.That(lines[0].Origin).IsEqualTo(new Point(4, 4));
            await Assert.That(lines[1].Text).IsEqualTo("x ");
            await Assert.That(lines[1].Origin).IsEqualTo(new Point(4, 18));
        }

        box.CaretIndex = 0;
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(7);
        Press(box, Key.Down);
        Press(box, Key.Home);
        await Assert.That(box.CaretIndex).IsEqualTo(8);
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(10);
        Press(box, Key.Down);
        Press(box, Key.Home);
        await Assert.That(box.CaretIndex).IsEqualTo(8);
    }

    [Test]
    public async Task EndAndVerticalNavigationPreserveTheVisualEndOfSoftWrappedLines()
    {
        var box = Create("abc def ghi");
        box.DispatchPointerPressed(new(4, 4));
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(4);
        await Assert.That(Caret(box)).IsEqualTo(new Rect(44, 4, 1, 14));
        Press(box, Key.Home);
        await Assert.That(box.CaretIndex).IsEqualTo(0);
        Press(box, Key.End);
        Press(box, Key.Down);
        await Assert.That(box.CaretIndex).IsEqualTo(8);
        await Assert.That(Caret(box)).IsEqualTo(new Rect(44, 18, 1, 14));
        Press(box, Key.Home);
        await Assert.That(box.CaretIndex).IsEqualTo(4);
        Press(box, Key.Down);
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(11);
        await Assert.That(Caret(box)).IsEqualTo(new Rect(34, 32, 1, 14));
    }

    [Test]
    public async Task FocusedInteriorCaretAndExplicitBackgroundAreRendered()
    {
        var background = new SolidColorBrush(Colors.Red);
        var box = Create("abc def");
        box.Background = background;
        box.DispatchPointerPressed(new(15, 4));
        await Assert.That(box.CaretIndex).IsEqualTo(1);
        await Assert.That(Caret(box)).IsEqualTo(new Rect(14, 4, 1, 14));
        using var drawing = new DrawingContext();
        box.RenderDrawing(drawing);
        await Assert.That(((RectangleDrawCommand)drawing.Commands[0]).Brush).IsSameReferenceAs(background);
    }

    [Test]
    public async Task TrailingCarriageReturnNavigationResolvesToLastVisibleLine()
    {
        // A trailing CR is omitted from the displayed paragraph but remains editable source text.
        var box = Create("abc\r");
        box.CaretIndex = box.Text.Length;
        Press(box, Key.Home);
        await Assert.That(box.CaretIndex).IsEqualTo(0);
        box.CaretIndex = box.Text.Length;
        Press(box, Key.End);
        await Assert.That(box.CaretIndex).IsEqualTo(3);
    }

    [Test]
    public async Task InfiniteMeasureLeavesWrappedTextOnOneLine()
    {
        var box = new TextBox { Text = "abc def", FontSize = 10, TextWrapping = TextWrapping.Wrap };
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize).IsEqualTo(new Size(78, 22));
    }

    [Test]
    public async Task CharacterCasingAcceptsDefinedModesAndRejectsUndefinedMode()
    {
        var box = new TextBox { CharacterCasing = CharacterCasing.Lower };
        box.RaiseEvent(new TextCompositionEventArgs("Ab") { RoutedEvent = UIElement.TextInputEvent });
        await Assert.That(box.Text).IsEqualTo("ab");
        box.CharacterCasing = CharacterCasing.Upper;
        box.RaiseEvent(new TextCompositionEventArgs("Cd") { RoutedEvent = UIElement.TextInputEvent });
        await Assert.That(box.Text).IsEqualTo("abCD");
        await Assert.That(() => box.CharacterCasing = (CharacterCasing)int.MaxValue).Throws<ArgumentException>();
    }

    private static TextBox Create(string text)
    {
        var box = new TextBox { Text = text, FontSize = 10, TextWrapping = TextWrapping.Wrap };
        box.Measure(new(48, 100));
        box.Arrange(new(0, 0, 48, 100));
        return box;
    }

    private static void Press(TextBox box, Key key) =>
        box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    private static Rect Caret(TextBox box)
    {
        using var drawing = new DrawingContext();
        box.RenderDrawing(drawing);
        return drawing.Commands.OfType<RectangleDrawCommand>().Last().Rect;
    }

    private sealed class FixedMeasurer : ITextMeasurer
    {
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}

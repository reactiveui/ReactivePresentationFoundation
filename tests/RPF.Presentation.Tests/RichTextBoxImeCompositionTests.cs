// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a rich text box shows the composition of an input method inside its document and talks to the input method of its window.</summary>
[NotInParallel]
public sealed class RichTextBoxImeCompositionTests
{
    /// <summary>The text that the checks start from.</summary>
    private const string Original = "abcd";

    /// <summary>The first preedit text.</summary>
    private const string Preedit = "ni";

    /// <summary>The second preedit text.</summary>
    private const string LongerPreedit = "nihao";

    /// <summary>The committed text.</summary>
    private const string Committed = "你好";

    /// <summary>The offset of the first selected character.</summary>
    private const int SelectionOffset = 1;

    /// <summary>The length of the selection.</summary>
    private const int SelectionSize = 2;

    /// <summary>The caret index inside the longer preedit text.</summary>
    private const int PreeditCaret = 3;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The start of a composition replaces the selection with the preedit text, puts the caret where the input method says and reports the selection as composing text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartReplacesTheSelectionWithThePreedit()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, 1, null);
            return (scene.PlainText(), scene.TextBeforeCaret(), scene.Box.Selection.IsEmpty, scene.TextChanges, scene.Events);
        });

        await Assert.That(result.Item1).IsEqualTo("anid");
        await Assert.That(result.Item2).IsEqualTo("an");
        await Assert.That(result.IsEmpty).IsTrue();
        await Assert.That(result.TextChanges).IsGreaterThan(0);
        await Assert.That(result.Events).IsEqualTo("TextInputStart:C[bc]");
    }

    /// <summary>An update replaces the composition range with the new preedit text and reports the old composing text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdateReplacesTheCompositionRange()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.SetPreedit(scene.Box, LongerPreedit, PreeditCaret, null);
            return (scene.PlainText(), scene.TextBeforeCaret(), scene.Events);
        });

        await Assert.That(result.Item1).IsEqualTo("anihaod");
        await Assert.That(result.Item2).IsEqualTo("anih");
        await Assert.That(result.Events).IsEqualTo("TextInputStart:C[bc],TextInputUpdate:C[ni]");
    }

    /// <summary>A commit replaces the composition text with the committed text, reports the result range, which covers the committed text, and puts the caret behind it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitReplacesTheCompositionWithTheResult()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.Commit(scene.Box, Committed);
            return (scene.PlainText(), scene.TextBeforeCaret(), scene.Box.Selection.IsEmpty, scene.Events, scene.Router.IsComposing);
        });

        await Assert.That(result.Item1).IsEqualTo($"a{Committed}d");
        await Assert.That(result.Item2).IsEqualTo($"a{Committed}");
        await Assert.That(result.IsEmpty).IsTrue();
        await Assert.That(result.Events).IsEqualTo($"TextInputStart:C[bc],TextInput:R[{Committed}]");
        await Assert.That(result.IsComposing).IsFalse();
    }

    /// <summary>The whole composition is one undo unit, and undo restores the text from before it started.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WholeCompositionIsOneUndoUnit()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.SetPreedit(scene.Box, LongerPreedit, -1, null);
            var composing = scene.PlainText();
            scene.Router.Commit(scene.Box, Committed);
            var afterCommit = scene.PlainText();
            var undone = scene.Box.Undo();
            var restored = scene.PlainText();
            return (composing, afterCommit, undone, restored, scene.Box.CanUndo);
        });

        await Assert.That(result.composing).IsEqualTo("anihaod");
        await Assert.That(result.afterCommit).IsEqualTo($"a{Committed}d");
        await Assert.That(result.undone).IsTrue();
        await Assert.That(result.restored).IsEqualTo(Original);
        await Assert.That(result.CanUndo).IsFalse();
    }

    /// <summary>The composition text is underlined while it is shown and the underline is gone after the commit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionTextIsUnderlined()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            var before = scene.UnderlineCount();
            scene.Router.SetPreedit(scene.Box, Preedit, -1, [new ImePreeditRun(0, Preedit.Length, ImePreeditStyle.TargetConverted)]);
            var during = scene.UnderlineCount();
            scene.Router.Commit(scene.Box, Committed);
            return (before, during, after: scene.UnderlineCount());
        });

        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.during).IsGreaterThan(0);
        await Assert.That(result.after).IsEqualTo(0);
    }

    /// <summary>The clauses are underlined as the composition adorner of WPF does: dotted for input and converted, solid for the target, none for an error or a fixed clause.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClauseStylesDrawTheLinesOfTheCompositionAdorner()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var dotted = UnderlinesOf(factory, ImePreeditStyle.Input);
            var converted = UnderlinesOf(factory, ImePreeditStyle.Converted);
            var target = UnderlinesOf(factory, ImePreeditStyle.TargetConverted);
            var notConverted = UnderlinesOf(factory, ImePreeditStyle.TargetNotConverted);
            var error = UnderlinesOf(factory, ImePreeditStyle.InputError);
            var fixedClause = UnderlinesOf(factory, ImePreeditStyle.FixedConverted);
            return (dotted, converted, target, notConverted, error: error.Count, fixedClause: fixedClause.Count);
        });

        await Assert.That(result.dotted.Count).IsEqualTo(1);
        await Assert.That(result.dotted[0].Dashes).IsGreaterThan(0);
        await Assert.That(result.converted[0].Dashes).IsGreaterThan(0);
        await Assert.That(result.target[0].Dashes).IsEqualTo(0);
        await Assert.That(result.notConverted[0].Dashes).IsEqualTo(0);
        await Assert.That(result.target[0].Thickness).IsGreaterThan(result.notConverted[0].Thickness);
        await Assert.That(result.error).IsEqualTo(0);
        await Assert.That(result.fixedClause).IsEqualTo(0);
    }

    /// <summary>The result of a composition is filtered as typed text is: a rich text box that takes no return drops line breaks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResultIsFilteredLikeTypedText()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.AcceptsReturn = false;
            scene.Select(Original.Length, 0);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.Commit(scene.Box, "x\ry");
            return scene.PlainText();
        });

        await Assert.That(result).IsEqualTo($"{Original}xy");
    }

    /// <summary>A read-only rich text box takes no composition and tells the input method to stay off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyBoxTakesNoComposition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.IsReadOnly = true;
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            return (scene.PlainText(), scene.Router.IsComposing, enabled: scene.LastEnabledCall());
        });

        await Assert.That(result.Item1).IsEqualTo(Original);
        await Assert.That(result.IsComposing).IsFalse();
        await Assert.That(result.enabled).IsEqualTo("enabled:False:Normal");
    }

    /// <summary>Losing keyboard focus completes the composition with its preedit text, resets the input method and disables it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LosingFocusCompletesTheComposition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Select(Original.Length, 0);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            _ = Keyboard.Focus(null);
            return (scene.PlainText(), scene.Router.IsComposing, scene.LastEnabledCall(), scene.Host.TextInputCalls.Contains("reset"));
        });

        await Assert.That(result.Item1).IsEqualTo($"{Original}{Preedit}");
        await Assert.That(result.IsComposing).IsFalse();
        await Assert.That(result.Item3).IsEqualTo("enabled:False:Normal");
        await Assert.That(result.Item4).IsTrue();
    }

    /// <summary>A programmatic change of the document ends the composition without putting the composition text back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgrammaticChangeEndsTheComposition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Box.Document.Blocks.Clear();
            scene.Box.Document.Blocks.Add(new Paragraph(new Run("zzz")));
            return (scene.PlainText(), scene.Router.IsComposing, scene.Host.TextInputCalls.Contains("reset"));
        });

        await Assert.That(result.Item1).IsEqualTo("zzz");
        await Assert.That(result.IsComposing).IsFalse();
        await Assert.That(result.Item3).IsTrue();
    }

    /// <summary>A handler that handles the start event keeps the document unchanged, and a handler that changes the document ends the composition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlersCanStopTheComposition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var handled = new Scene(factory, Original);
            TextCompositionEventHandler handle = static (_, e) => e.Handled = true;
            TextCompositionManager.AddPreviewTextInputStartHandler(handled.Box, handle);
            handled.Router.SetPreedit(handled.Box, Preedit, -1, null);
            TextCompositionManager.RemovePreviewTextInputStartHandler(handled.Box, handle);

            using var changed = new Scene(factory, Original);
            TextCompositionEventHandler change = (_, _) => changed.Box.Document.Blocks.Add(new Paragraph(new Run("changed")));
            TextCompositionManager.AddTextInputStartHandler(changed.Box, change);
            changed.Router.SetPreedit(changed.Box, Preedit, -1, null);
            TextCompositionManager.RemoveTextInputStartHandler(changed.Box, change);
            return (handled.PlainText(), handled.Router.IsComposing, changed.PlainText(), changed.Router.IsComposing);
        });

        await Assert.That(result.Item1).IsEqualTo(Original);
        await Assert.That(result.Item2).IsFalse();
        await Assert.That(result.Item3).IsEqualTo($"{Original}\r\nchanged");
        await Assert.That(result.Item4).IsFalse();
    }

    /// <summary>The input method is enabled with the purpose of the input scope and the input method properties turn it off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputMethodPropertiesControlTheBackend()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            var initial = scene.LastEnabledCall();
            InputMethod.SetInputScope(scene.Box, new InputScope { Names = { new InputScopeName(InputScopeNameValue.Number) } });
            var numeric = scene.LastEnabledCall();
            InputMethod.SetPreferredImeState(scene.Box, InputMethodState.Off);
            return (initial, numeric, preferredOff: scene.LastEnabledCall());
        });

        await Assert.That(result.initial).IsEqualTo("enabled:True:Normal");
        await Assert.That(result.numeric).IsEqualTo("enabled:True:Number");
        await Assert.That(result.preferredOff).IsEqualTo("enabled:False:Number");
    }

    /// <summary>The caret rectangle is reported in window coordinates when the box gets focus and again when the caret moves during a composition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretRectangleIsReported()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            var onFocus = scene.Host.CaretRectangles.Count;
            scene.Select(Original.Length, 0);
            scene.Router.SetPreedit(scene.Box, LongerPreedit, -1, null);
            var afterStart = scene.Host.CaretRectangles[^1];
            scene.Router.SetPreedit(scene.Box, Preedit, 0, null);
            var afterUpdate = scene.Host.CaretRectangles[^1];
            var box = scene.Box.TransformToAncestor(scene.Window).TransformBounds(new(0, 0, scene.Box.ActualWidth, scene.Box.ActualHeight));
            return (onFocus, afterStart, afterUpdate, box);
        });

        await Assert.That(result.onFocus).IsGreaterThan(0);
        await Assert.That(result.afterStart.Height).IsGreaterThan(0);
        await Assert.That(result.afterUpdate.X).IsLessThan(result.afterStart.X);
        await Assert.That(result.box.Contains(new Point(result.afterStart.X, result.afterStart.Y))).IsTrue();
    }

    /// <summary>The text around the caret is reported without the composition text, and a deletion request removes the text around the caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurroundingTextExcludesTheCompositionAndCanBeDeleted()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, "abcde");
            scene.Select(PreeditCaret, 0);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            var whileComposing = scene.Host.TextInputCalls.FindLast(static call => call.StartsWith("surrounding", StringComparison.Ordinal));
            scene.Router.Commit(scene.Box, "X");
            var deleted = scene.Router.DeleteSurroundingText(scene.Box, 1, 1);
            return (whileComposing, scene.PlainText(), deleted);
        });

        await Assert.That(result.whileComposing).IsEqualTo($"surrounding:abcde:{PreeditCaret}:{PreeditCaret}");
        await Assert.That(result.Item2).IsEqualTo("abce");
        await Assert.That(result.deleted).IsTrue();
    }

    /// <summary>Shows a composition with one clause of a style and gets the lines that the box draws under it.</summary>
    /// <param name="factory">The factory of the test hosts.</param>
    /// <param name="style">The style of the clause.</param>
    /// <returns>The number of dashes and the thickness of the pen of each line.</returns>
    private static List<(int Dashes, double Thickness)> UnderlinesOf(PopupTests.TestHostFactory factory, ImePreeditStyle style)
    {
        using var scene = new Scene(factory, Original);
        scene.Router.SetPreedit(scene.Box, Preedit, -1, [new ImePreeditRun(0, Preedit.Length, style)]);
        return scene.UnderlinePens();
    }

    /// <summary>Holds a shown window with a focused rich text box, its host and a router that is wired to the host, and records the composition events of the box.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The prefix of the calls that enable or disable the input method.</summary>
        private const string EnabledPrefix = "enabled";

        /// <summary>The width of the window.</summary>
        private const double WindowSize = 300;

        /// <summary>The width of the rich text box.</summary>
        private const double BoxWidth = 200;

        /// <summary>The height of the rich text box.</summary>
        private const double BoxHeight = 60;

        /// <summary>The length of the line break that ends a paragraph in plain text.</summary>
        private const int LineBreakLength = 2;

        /// <summary>The log of the composition events.</summary>
        private readonly List<string> _events = [];

        /// <summary>The handler that records the text changes.</summary>
        private readonly TextChangedEventHandler _changed;

        /// <summary>The handler that records the composition ranges.</summary>
        private readonly TextCompositionEventHandler _composition;

        /// <summary>The run that holds the text.</summary>
        private readonly Run _run;

        /// <summary>The number of text changes.</summary>
        private int _textChanges;

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        /// <param name="factory">The factory of the test hosts.</param>
        /// <param name="text">The initial text.</param>
        public Scene(PopupTests.TestHostFactory factory, string text)
        {
            _run = new(text);
            Box = new() { Width = BoxWidth, Height = BoxHeight, Document = new(new Paragraph(_run)) };
            Window = new() { Width = WindowSize, Height = WindowSize, Content = Box };
            Window.Show();
            Host = factory.Hosts[^1];
            Router = new(() => Host.TextInputCalls.Add("forget"));
            Host.Router = Router;
            _changed = (_, _) => _textChanges++;
            _composition = (_, e) => _events.Add(Describe(e));
            Box.TextChanged += _changed;
            TextCompositionManager.AddTextInputStartHandler(Box, _composition);
            TextCompositionManager.AddTextInputUpdateHandler(Box, _composition);
            Box.AddHandler(UIElement.TextInputEvent, _composition, true);
            _ = Keyboard.Focus(Box);
            _textChanges = 0;
        }

        /// <summary>Gets the rich text box.</summary>
        public RichTextBox Box { get; }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the host of the window.</summary>
        public PopupTests.TestHost Host { get; }

        /// <summary>Gets the router that raises the composition events.</summary>
        public ImeCompositionRouter Router { get; }

        /// <summary>Gets the number of text changes since the box got focus.</summary>
        public int TextChanges => _textChanges;

        /// <summary>Gets the recorded composition events, joined.</summary>
        public string Events => string.Join(",", _events);

        /// <summary>Selects a range of the text of the first run.</summary>
        /// <param name="offset">The offset of the first selected character.</param>
        /// <param name="length">The number of selected characters.</param>
        public void Select(int offset, int length) =>
            Box.Selection.Select(_run.ContentStart.GetPositionAtOffset(offset)!, _run.ContentStart.GetPositionAtOffset(offset + length)!);

        /// <summary>Gets the text of the document without its final paragraph break.</summary>
        /// <returns>The plain text.</returns>
        public string PlainText()
        {
            var text = new TextRange(Box.Document.ContentStart, Box.Document.ContentEnd).Text;
            return text.EndsWith("\r\n", StringComparison.Ordinal) ? text[..^LineBreakLength] : text;
        }

        /// <summary>Gets the text between the start of the document and the caret.</summary>
        /// <returns>The text.</returns>
        public string TextBeforeCaret() => new TextRange(Box.Document.ContentStart, Box.CaretPosition).Text;

        /// <summary>Counts the lines that the box draws, which are the lines of composition underlines.</summary>
        /// <returns>The number of lines.</returns>
        public int UnderlineCount() => UnderlinePens().Count;

        /// <summary>Gets the pens of the lines that the box draws, which are the lines of composition underlines.</summary>
        /// <returns>The number of dashes and the thickness of the pen of each line.</returns>
        public List<(int Dashes, double Thickness)> UnderlinePens()
        {
            Box.UpdateLayout();
            using var drawing = new DrawingRecorder();
            RichTextBoxTestViews.RenderDocument(Box, drawing);
            var pens = new List<(int Dashes, double Thickness)>();
            foreach (var command in drawing.Commands)
            {
                if (command is GeometryDrawCommand { Geometry: LineGeometry, Pen: { } pen })
                {
                    pens.Add((pen.DashStyle.Dashes.Count, pen.Thickness));
                }
            }

            return pens;
        }

        /// <summary>Gets the last call that enabled or disabled the input method.</summary>
        /// <returns>The call, or null.</returns>
        public string? LastEnabledCall() => Host.TextInputCalls.FindLast(static call => call.StartsWith(EnabledPrefix, StringComparison.Ordinal));

        /// <summary>Closes the window.</summary>
        public void Dispose()
        {
            Box.TextChanged -= _changed;
            _ = Keyboard.Focus(null);
            Window.Close();
        }

        /// <summary>Describes the composing or committed text that an event reports.</summary>
        /// <param name="e">The event data.</param>
        /// <returns>The event name with the text between the composition or result pointers.</returns>
        private static string Describe(TextCompositionEventArgs e) => e.TextComposition switch
        {
            FrameworkRichTextComposition { CompositionStart: { } start, CompositionEnd: { } end } => $"{e.RoutedEvent.Name}:C[{new TextRange(start, end).Text}]",
            FrameworkRichTextComposition { ResultStart: { } start, ResultEnd: { } end } => $"{e.RoutedEvent.Name}:R[{new TextRange(start, end).Text}]",
            _ => e.RoutedEvent.Name,
        };
    }
}

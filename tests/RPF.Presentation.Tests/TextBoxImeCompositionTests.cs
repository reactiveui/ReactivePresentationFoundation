// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text box shows the composition of an input method inside its text and talks to the input method of its window.</summary>
[NotInParallel]
public sealed class TextBoxImeCompositionTests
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

    /// <summary>The number of text changes that a start and an update or an update and a commit raise.</summary>
    private const int TwoChanges = 2;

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

    /// <summary>Renders a colored dashed line and a squiggle from consecutive preedit updates.</summary>
    /// <param name="rich">Whether to use a rich text editor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreeditUsesServiceLineColorAndShape(bool rich)
    {
        var result = await PopupTests.OnUiThread(factory =>
        {
            const double WindowSize = 300;
            const double BoxWidth = 150;
            const double BoxHeight = 100;
            TextBoxBase box = rich ? new RichTextBox() : new TextBox();
            box.Width = BoxWidth;
            box.Height = BoxHeight;
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = box };
            var router = new ImeCompositionRouter();
            window.Show();
            _ = Keyboard.Focus(box);
            try
            {
                return (dashed: RenderClause(router, box, ImePreeditStyle.Dashed), wave: RenderClause(router, box, ImePreeditStyle.Squiggle));
            }
            finally
            {
                _ = Keyboard.Focus(null);
                window.Close();
            }
        });

        const double BoldThickness = 0.08;
        const double BoldDash = 0.39;
        const double BoldSpace = 0.06;
        const double Tolerance = 0.00001;
        await Assert.That(result.dashed.Found).IsTrue();
        await Assert.That(Math.Abs(result.dashed.Dash - (BoldDash / BoldThickness))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.dashed.Gap - (BoldSpace / BoldThickness))).IsLessThan(Tolerance);
        await Assert.That(result.wave.Found).IsTrue();
        await Assert.That(result.wave.Dash).IsEqualTo(0);
    }

    /// <summary>Commit replaces both UTF-16 units and the next preedit starts at the resulting caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitSurrogatePairAndRestartAtCollapsedCaret()
    {
        const string Pair = "\U0001F642";
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Pair, Pair.Length, null);
            FrameworkTextComposition? commit = null;
            FrameworkTextComposition? restart = null;
            TextCompositionManager.AddPreviewTextInputHandler(scene.Box, (_, args) => commit = (FrameworkTextComposition)args.TextComposition);
            TextCompositionManager.AddPreviewTextInputStartHandler(scene.Box, (_, args) => restart = (FrameworkTextComposition)args.TextComposition);
            scene.Router.Commit(scene.Box, "x");
            var committed = scene.Box.Text;
            var caret = scene.Box.CaretIndex;
            scene.Router.SetPreedit(scene.Box, "y", 1, null);
            return (commit!.ResultOffset, commit.ResultLength, committed, caret, restart!.CompositionOffset, restart.CompositionLength, scene.Box.Text);
        });

        await Assert.That(result.ResultOffset).IsEqualTo(SelectionOffset);
        await Assert.That(result.ResultLength).IsEqualTo(Pair.Length);
        await Assert.That(result.committed).IsEqualTo("axd");
        await Assert.That(result.caret).IsEqualTo(SelectionOffset + 1);
        await Assert.That(result.CompositionOffset).IsEqualTo(result.caret);
        await Assert.That(result.CompositionLength).IsEqualTo(0);
        await Assert.That(result.Text).IsEqualTo("axyd");
    }

    /// <summary>The start of a composition replaces the selection with the preedit text, puts the caret where the input method says and raises one text change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartReplacesTheSelectionWithThePreedit()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, 1, null);
            return (scene.Box.Text, scene.Box.CaretIndex, scene.Box.SelectionLength, scene.TextChanges, scene.Offsets);
        });

        await Assert.That(result.Text).IsEqualTo("anid");
        await Assert.That(result.CaretIndex).IsEqualTo(SelectionOffset + 1);
        await Assert.That(result.SelectionLength).IsEqualTo(0);
        await Assert.That(result.TextChanges).IsEqualTo(1);
        await Assert.That(result.Offsets).IsEqualTo("TextInputStart:C1+2");
    }

    /// <summary>An update replaces the composition range with the new preedit text and reports the range of the old one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdateReplacesTheCompositionRange()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.SetPreedit(scene.Box, LongerPreedit, PreeditCaret, null);
            return (scene.Box.Text, scene.Box.CaretIndex, scene.TextChanges, scene.Offsets);
        });

        await Assert.That(result.Text).IsEqualTo("anihaod");
        await Assert.That(result.CaretIndex).IsEqualTo(SelectionOffset + PreeditCaret);
        await Assert.That(result.TextChanges).IsEqualTo(TwoChanges);
        await Assert.That(result.Offsets).IsEqualTo("TextInputStart:C1+2,TextInputUpdate:C1+2");
    }

    /// <summary>A commit replaces the composition text with the committed text, reports the range of the result and puts the caret behind it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitReplacesTheCompositionWithTheResult()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.Commit(scene.Box, Committed);
            return (scene.Box.Text, scene.Box.CaretIndex, scene.Box.SelectionLength, scene.TextChanges, scene.Offsets, scene.Router.IsComposing, scene.Box.IsUndoEnabled);
        });

        await Assert.That(result.Text).IsEqualTo($"a{Committed}d");
        await Assert.That(result.CaretIndex).IsEqualTo(SelectionOffset + Committed.Length);
        await Assert.That(result.SelectionLength).IsEqualTo(0);
        await Assert.That(result.TextChanges).IsEqualTo(TwoChanges);
        await Assert.That(result.Offsets).IsEqualTo("TextInputStart:C1+2,TextInput:R1+2");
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
            scene.Box.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.SetPreedit(scene.Box, LongerPreedit, -1, null);
            scene.Router.Commit(scene.Box, Committed);
            var undone = scene.Box.Undo();
            var restored = scene.Box.Text;
            var canUndoAgain = scene.Box.CanUndo;
            return (undone, restored, canUndoAgain);
        });

        await Assert.That(result.undone).IsTrue();
        await Assert.That(result.restored).IsEqualTo(Original);
        await Assert.That(result.canUndoAgain).IsFalse();
    }

    /// <summary>Cancelling a composition removes its text, and the selection that it replaced stays gone, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelRemovesTheCompositionText()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.Select(SelectionOffset, SelectionSize);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Router.SetPreedit(scene.Box, string.Empty, -1, null);
            return (scene.Box.Text, scene.Box.CaretIndex, scene.Router.IsComposing);
        });

        await Assert.That(result.Text).IsEqualTo("ad");
        await Assert.That(result.CaretIndex).IsEqualTo(SelectionOffset);
        await Assert.That(result.IsComposing).IsFalse();
    }

    /// <summary>The result is limited by MaxLength, cased by CharacterCasing and cut at a line break without AcceptsReturn, but the preedit is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResultFollowsTheTextBoxFilters()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var limited = new Scene(factory, Original);
            limited.Box.MaxLength = Original.Length + 1;
            limited.Box.Select(Original.Length, 0);
            limited.Router.SetPreedit(limited.Box, LongerPreedit, -1, null);
            var preeditText = limited.Box.Text;
            limited.Router.Commit(limited.Box, Committed);

            using var cased = new Scene(factory, string.Empty);
            cased.Box.CharacterCasing = CharacterCasing.Upper;
            cased.Router.SetPreedit(cased.Box, Preedit, -1, null);
            cased.Router.Commit(cased.Box, "ab\r\ncd");
            return (preeditText, limited.Box.Text, cased.Box.Text);
        });

        await Assert.That(result.preeditText).IsEqualTo(Original + LongerPreedit);
        await Assert.That(result.Item2).IsEqualTo(Original + Committed[0]);
        await Assert.That(result.Item3).IsEqualTo("AB");
    }

    /// <summary>A read-only text box takes no composition and tells the input method to stay off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyTextBoxTakesNoComposition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Box.IsReadOnly = true;
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            return (scene.Box.Text, scene.Router.IsComposing, enabled: scene.LastEnabledCall());
        });

        await Assert.That(result.Text).IsEqualTo(Original);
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
            scene.Box.Select(Original.Length, 0);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            _ = Keyboard.Focus(null);
            var enabled = scene.LastEnabledCall();
            return (scene.Box.Text, scene.Router.IsComposing, enabled, scene.Host.TextInputCalls.Contains("reset"));
        });

        await Assert.That(result.Text).IsEqualTo(Original + Preedit);
        await Assert.That(result.IsComposing).IsFalse();
        await Assert.That(result.enabled).IsEqualTo("enabled:False:Normal");
        await Assert.That(result.Item4).IsTrue();
    }

    /// <summary>A programmatic text change ends the composition without putting the composition text back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgrammaticTextChangeEndsTheComposition()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            scene.Box.Text = "zzz";
            return (scene.Box.Text, scene.Router.IsComposing, scene.Host.TextInputCalls.Contains("reset"));
        });

        await Assert.That(result.Text).IsEqualTo("zzz");
        await Assert.That(result.IsComposing).IsFalse();
        await Assert.That(result.Item3).IsTrue();
    }

    /// <summary>A handler that handles the start event keeps the text unchanged, and a handler that changes the text ends the composition.</summary>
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
            TextCompositionEventHandler change = (_, _) => changed.Box.Text = "changed";
            TextCompositionManager.AddTextInputStartHandler(changed.Box, change);
            changed.Router.SetPreedit(changed.Box, Preedit, -1, null);
            TextCompositionManager.RemoveTextInputStartHandler(changed.Box, change);
            return (handled.Box.Text, handled.Router.IsComposing, changed.Box.Text, changed.Router.IsComposing);
        });

        await Assert.That(result.Item1).IsEqualTo(Original);
        await Assert.That(result.Item2).IsFalse();
        await Assert.That(result.Item3).IsEqualTo("changed");
        await Assert.That(result.Item4).IsFalse();
    }

    /// <summary>The input method is enabled with the purpose of the input scope, and the input method properties and the password box turn it off.</summary>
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
            var preferredOff = scene.LastEnabledCall();
            InputMethod.SetPreferredImeState(scene.Box, InputMethodState.DoNotCare);
            InputMethod.SetIsInputMethodEnabled(scene.Box, false);
            var disabled = scene.LastEnabledCall();
            return (initial, numeric, preferredOff, disabled, InputMethod.GetIsInputMethodEnabled(new PasswordBox()));
        });

        await Assert.That(result.initial).IsEqualTo("enabled:True:Normal");
        await Assert.That(result.numeric).IsEqualTo("enabled:True:Number");
        await Assert.That(result.preferredOff).IsEqualTo("enabled:False:Number");
        await Assert.That(result.disabled).IsEqualTo("enabled:False:Number");
        await Assert.That(result.Item5).IsFalse();
    }

    /// <summary>The caret rectangle is reported in window coordinates when the text box gets focus and again when the caret moves during a composition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretRectangleIsReported()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, Original);
            var onFocus = scene.Host.CaretRectangles.Count;
            scene.Box.Select(Original.Length, 0);
            var afterMove = scene.Host.CaretRectangles.Count;
            var box = scene.Box.TransformToAncestor(scene.Window).TransformBounds(new(0, 0, scene.Box.ActualWidth, scene.Box.ActualHeight));
            return (onFocus, afterMove, scene.Host.CaretRectangles[^1], box);
        });

        await Assert.That(result.onFocus).IsGreaterThan(0);
        await Assert.That(result.afterMove).IsGreaterThanOrEqualTo(result.onFocus);
        await Assert.That(result.Item3.Height).IsGreaterThan(0);
        await Assert.That(result.box.Contains(new Point(result.Item3.X, result.Item3.Y))).IsTrue();
    }

    /// <summary>The text around the caret is reported without the composition text, and a deletion request removes the text around the caret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurroundingTextExcludesTheCompositionAndCanBeDeleted()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            using var scene = new Scene(factory, "abcde");
            scene.Box.Select(PreeditCaret, 0);
            scene.Router.SetPreedit(scene.Box, Preedit, -1, null);
            var whileComposing = scene.Host.TextInputCalls.FindLast(static call => call.StartsWith("surrounding", StringComparison.Ordinal));
            scene.Router.Commit(scene.Box, "X");
            var deleted = scene.Router.DeleteSurroundingText(scene.Box, 1, 1);
            return (whileComposing, scene.Box.Text, deleted, scene.Box.CaretIndex);
        });

        await Assert.That(result.whileComposing).IsEqualTo($"surrounding:abcde:{PreeditCaret}:{PreeditCaret}");
        await Assert.That(result.Text).IsEqualTo("abce");
        await Assert.That(result.deleted).IsTrue();
        await Assert.That(result.CaretIndex).IsEqualTo(PreeditCaret);
    }

    /// <summary>Records the colored line in one preedit update.</summary>
    /// <param name="router">The composition router.</param>
    /// <param name="box">The editor.</param>
    /// <param name="style">The requested line.</param>
    /// <returns>Whether a mark was drawn and its dash pattern relative to pen thickness.</returns>
    private static (bool Found, double Dash, double Gap) RenderClause(ImeCompositionRouter router, TextBoxBase box, ImePreeditStyle style)
    {
        const uint RedArgb = 0xFFFF0000;
        router.SetPreedit(box, Preedit, -1, [new ImePreeditRun(0, Preedit.Length, style) { UnderlineArgb = RedArgb, BoldUnderline = true }]);
        box.UpdateLayout();
        using var drawing = new DrawingRecorder();
        var view = box.Template?.FindName(RichTextBoxTestViews.ContentHostName, box) is ScrollViewer { Content: UIElement content } ? content : box;
        view.RenderDrawing(drawing);

        foreach (var command in drawing.Commands)
        {
            if (command is GeometryDrawCommand { Geometry: { } geometry, Pen: { Brush: SolidColorBrush brush } pen } && brush.Color == Colors.Red)
            {
                return geometry is LineGeometry && pen.DashStyle.Dashes.Count == 2
                    ? (true, pen.DashStyle.Dashes[0] / pen.Thickness, pen.DashStyle.Dashes[1] / pen.Thickness)
                    : (geometry is StreamGeometry && !geometry.Bounds.IsEmpty, 0, 0);
            }
        }

        return default;
    }

    /// <summary>Holds a shown window with a focused text box, its host and a router that is wired to the host, and records the composition events of the box.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The prefix of the calls that enable or disable the input method.</summary>
        private const string EnabledPrefix = "enabled";

        /// <summary>The width of the window.</summary>
        private const double WindowSize = 300;

        /// <summary>The width of the text box.</summary>
        private const double BoxWidth = 150;

        /// <summary>The height of the text box.</summary>
        private const double BoxHeight = 30;

        /// <summary>The log of the composition events.</summary>
        private readonly List<string> _offsets = [];

        /// <summary>The handler that records the text changes.</summary>
        private readonly TextChangedEventHandler _changed;

        /// <summary>The handler that records the composition ranges.</summary>
        private readonly TextCompositionEventHandler _composition;

        /// <summary>The number of text changes.</summary>
        private int _textChanges;

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        /// <param name="factory">The factory of the test hosts.</param>
        /// <param name="text">The initial text.</param>
        public Scene(PopupTests.TestHostFactory factory, string text)
        {
            Box = new() { Width = BoxWidth, Height = BoxHeight, Text = text };
            Window = new() { Width = WindowSize, Height = WindowSize, Content = Box };
            Window.Show();
            Host = factory.Hosts[^1];
            Router = new(() => Host.TextInputCalls.Add("forget"));
            Host.Router = Router;
            _changed = (_, _) => _textChanges++;
            _composition = (_, e) => _offsets.Add(Describe(e));
            Box.TextChanged += _changed;
            TextCompositionManager.AddTextInputStartHandler(Box, _composition);
            TextCompositionManager.AddTextInputUpdateHandler(Box, _composition);
            Box.AddHandler(UIElement.TextInputEvent, _composition, true);
            _ = Keyboard.Focus(Box);
            _textChanges = 0;
        }

        /// <summary>Gets the text box.</summary>
        public TextBox Box { get; }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the host of the window.</summary>
        public PopupTests.TestHost Host { get; }

        /// <summary>Gets the router that raises the composition events.</summary>
        public ImeCompositionRouter Router { get; }

        /// <summary>Gets the number of text changes since the text box got focus.</summary>
        public int TextChanges => _textChanges;

        /// <summary>Gets the recorded composition ranges, joined.</summary>
        public string Offsets => string.Join(",", _offsets);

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

        /// <summary>Describes the range of the composition that an event reports.</summary>
        /// <param name="e">The event data.</param>
        /// <returns>The event name with the range of the composing or the committed text.</returns>
        private static string Describe(TextCompositionEventArgs e) => e.TextComposition switch
        {
            FrameworkTextComposition { CompositionOffset: >= 0 } c => $"{e.RoutedEvent.Name}:C{c.CompositionOffset}+{c.CompositionLength}",
            FrameworkTextComposition c => $"{e.RoutedEvent.Name}:R{c.ResultOffset}+{c.ResultLength}",
            _ => e.RoutedEvent.Name,
        };
    }
}

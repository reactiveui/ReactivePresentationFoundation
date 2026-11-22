// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies spell checking of a text box: the errors it reports, how they follow edits, correcting and ignoring them, the squiggles and the context menu.</summary>
[NotInParallel]
public sealed class TextBoxSpellCheckTests
{
    /// <summary>A sentence with one misspelled word.</summary>
    private const string Sentence = "the dgo cat";

    /// <summary>The number of errors of the text of the squiggle test.</summary>
    private const int TwoErrors = 2;

    /// <summary>The window extent.</summary>
    private const double Extent = 200;

    /// <summary>The position of the mouse inside the text box.</summary>
    private const double Position = 8;

    /// <summary>The index of the second word of Sentence.</summary>
    private const int SecondWord = 4;

    /// <summary>The length of a three-letter word.</summary>
    private const int WordLength = 3;

    /// <summary>The index behind the second word of Sentence.</summary>
    private const int BehindSecondWord = 7;

    /// <summary>The index of the first word of Sentence after a word was put in front of it.</summary>
    private const int ShiftedStart = 8;

    /// <summary>The number of the middle character of a word of three.</summary>
    private const int MiddleCharacter = 1;

    /// <summary>The fixed advance used by the placed-line spelling test.</summary>
    private const double PlacedAdvance = 10;

    /// <summary>The width used to wrap the justified spelling example.</summary>
    private const double JustifiedWidth = 90;

    /// <summary>The tolerance for comparing positions.</summary>
    private const double PositionTolerance = 0.001;

    /// <summary>Stores the menu that opened last on this thread.</summary>
    [ThreadStatic]
    private static ContextMenu? _lastOpened;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Initializes static members of the <see cref="TextBoxSpellCheckTests"/> class, which watches the menus that open.</summary>
    static TextBoxSpellCheckTests() =>
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(static (sender, _) => _lastOpened = (ContextMenu)sender));

    /// <summary>Registers the test dictionary and deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        SpellCheckTestDictionaries.RegisterEnglish();
        _ = InMemoryClipboardBackend.Install();
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Removes the dictionaries and restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest()
    {
        SpellCheckDictionaries.Clear();
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>A text box reports nothing until spell checking is enabled, and nothing again after it is disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorsExistOnlyWhileSpellCheckingIsEnabled()
    {
        var box = new TextBox { Text = Sentence };
        var before = box.GetSpellingErrorStart(SecondWord);
        SpellCheck.SetIsEnabled(box, true);
        var enabled = box.GetSpellingErrorStart(SecondWord);
        box.SpellCheck.IsEnabled = false;

        await Assert.That(before).IsEqualTo(-1);
        await Assert.That(enabled).IsEqualTo(SecondWord);
        await Assert.That(box.GetSpellingError(SecondWord)).IsNull();
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward)).IsEqualTo(-1);
    }

    /// <summary>Every character of a misspelled word reports the error with its start and length; characters around it report none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryCharacterOfTheWordReportsTheError()
    {
        var box = SpellCheckTestDictionaries.CreateBox(Sentence);

        await Assert.That(box.GetSpellingErrorStart(SecondWord - 1)).IsEqualTo(-1);
        for (var index = SecondWord; index < BehindSecondWord; index++)
        {
            await Assert.That(box.GetSpellingErrorStart(index)).IsEqualTo(SecondWord);
            await Assert.That(box.GetSpellingErrorLength(index)).IsEqualTo(WordLength);
            await Assert.That(box.GetSpellingError(index)).IsNotNull();
        }

        await Assert.That(box.GetSpellingErrorStart(BehindSecondWord)).IsEqualTo(-1);
        await Assert.That(box.GetSpellingErrorLength(BehindSecondWord)).IsEqualTo(0);
        await Assert.That(box.GetSpellingError(box.Text.Length)).IsNull();
    }

    /// <summary>The search for the next error includes the error under the index going forward, and goes back to the start of the previous error going backward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NextErrorSearchFollowsTheDirection()
    {
        var box = SpellCheckTestDictionaries.CreateBox("dgo the dgo");

        await Assert.That(box.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward)).IsEqualTo(0);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(MiddleCharacter, LogicalDirection.Forward)).IsEqualTo(0);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(WordLength, LogicalDirection.Forward)).IsEqualTo(SecondWord + WordLength + 1);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(box.Text.Length, LogicalDirection.Forward)).IsEqualTo(-1);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(box.Text.Length, LogicalDirection.Backward)).IsEqualTo(SecondWord + WordLength + 1);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Backward)).IsEqualTo(-1);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(SecondWord + WordLength + 1, LogicalDirection.Backward)).IsEqualTo(0);
    }

    /// <summary>Errors follow the edits of the text: they move with text that is inserted before them, disappear when the word is fixed and appear when a word is broken.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorsFollowEdits()
    {
        var box = SpellCheckTestDictionaries.CreateBox(Sentence);
        box.Text = "dgo the dgo cat";
        var inserted = SpellCheckTestDictionaries.ErrorsOf(box);
        var firstStart = box.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);
        var secondStart = box.GetNextSpellingErrorCharacterIndex(WordLength, LogicalDirection.Forward);
        box.Text = "the dog cat";
        var fixedWord = SpellCheckTestDictionaries.ErrorsOf(box);
        box.AppendText(" hello wrld");
        var appended = SpellCheckTestDictionaries.ErrorsOf(box);
        box.Select(0, 0);
        box.SelectedText = "x";
        var broken = SpellCheckTestDictionaries.ErrorsOf(box);

        await Assert.That(inserted).IsEquivalentTo(["dgo", "dgo"]);
        await Assert.That(firstStart).IsEqualTo(0);
        await Assert.That(secondStart).IsEqualTo(ShiftedStart);
        await Assert.That(fixedWord).IsEmpty();
        await Assert.That(appended).IsEquivalentTo(["wrld"]);
        await Assert.That(broken).IsEquivalentTo(["xthe", "wrld"]);
    }

    /// <summary>The language of the box decides which dictionary checks its text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageOfTheBoxSelectsTheDictionary()
    {
        var box = SpellCheckTestDictionaries.CreateBox("the dgo");
        var english = SpellCheckTestDictionaries.ErrorsOf(box);
        box.Language = System.Windows.Markup.XmlLanguage.GetLanguage("qq-QQ");
        var unknown = SpellCheckTestDictionaries.ErrorsOf(box);
        box.Language = System.Windows.Markup.XmlLanguage.GetLanguage(SpellCheckTestDictionaries.English);
        var again = SpellCheckTestDictionaries.ErrorsOf(box);

        await Assert.That(english).IsEquivalentTo(["dgo"]);
        await Assert.That(unknown).IsEmpty();
        await Assert.That(again).IsEquivalentTo(["dgo"]);
    }

    /// <summary>The suggestions of an error name the intended word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuggestionsOfAnErrorNameTheIntendedWord()
    {
        var box = SpellCheckTestDictionaries.CreateBox(Sentence);

        await Assert.That(SpellCheckTestDictionaries.FirstSuggestion(box.GetSpellingError(SecondWord)!)).IsEqualTo("dog");
    }

    /// <summary>Correct replaces the word and puts the caret behind it; one undo restores the text, and the error is gone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorrectReplacesTheWordAsOneUndoUnit()
    {
        var box = SpellCheckTestDictionaries.CreateBox(Sentence);
        box.GetSpellingError(SecondWord)!.Correct("dog");
        var corrected = (box.Text, box.CaretIndex, Errors: SpellCheckTestDictionaries.ErrorsOf(box));
        _ = box.Undo();
        var undone = (box.Text, Errors: SpellCheckTestDictionaries.ErrorsOf(box));

        await Assert.That(corrected.Text).IsEqualTo("the dog cat");
        await Assert.That(corrected.CaretIndex).IsEqualTo(BehindSecondWord);
        await Assert.That(corrected.Errors).IsEmpty();
        await Assert.That(undone.Text).IsEqualTo(Sentence);
        await Assert.That(undone.Errors).IsEquivalentTo(["dgo"]);
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>Correcting with a text of another length moves the later errors, and null corrects to an empty text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorrectWithAnotherLengthMovesLaterErrors()
    {
        var box = SpellCheckTestDictionaries.CreateBox("dgo the wrld");
        box.GetSpellingError(0)!.Correct("hello");
        var longer = (box.Text, Errors: SpellCheckTestDictionaries.ErrorsOf(box));
        box.GetSpellingError(box.Text.Length - 1)!.Correct(null!);

        await Assert.That(longer.Text).IsEqualTo("hello the wrld");
        await Assert.That(longer.Errors).IsEquivalentTo(["wrld"]);
        await Assert.That(box.Text).IsEqualTo("hello the ");
    }

    /// <summary>IgnoreAll removes every occurrence of the word, without regard to case, and it applies to words typed later.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoreAllIgnoresTheWordInAnyCase()
    {
        var box = SpellCheckTestDictionaries.CreateBox("dgo the DGO wrld");
        box.GetSpellingError(0)!.IgnoreAll();
        var afterIgnore = SpellCheckTestDictionaries.ErrorsOf(box);
        box.AppendText(" Dgo");
        var afterTyping = SpellCheckTestDictionaries.ErrorsOf(box);
        var other = SpellCheckTestDictionaries.CreateBox("dgo");

        await Assert.That(afterIgnore).IsEquivalentTo(["wrld"]);
        await Assert.That(afterTyping).IsEquivalentTo(["wrld"]);
        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(other)).IsEquivalentTo(["dgo"]);
    }

    /// <summary>The checks of the arguments of the members follow WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexArgumentsAreChecked()
    {
        var box = SpellCheckTestDictionaries.CreateBox("the dgo");

        await Assert.That(() => box.GetSpellingError(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => box.GetSpellingErrorStart(box.Text.Length + 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => box.GetNextSpellingErrorCharacterIndex(-1, LogicalDirection.Forward)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(box.Text.Length, LogicalDirection.Backward)).IsEqualTo(SecondWord);
    }

    /// <summary>The background operation checks the changed words without a query, and squiggles follow the errors until the checking is disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SquigglesAreDrawnAfterTheBackgroundCheckAndRemovedWithTheError()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var box = new TextBox { Text = "dgo the wrld" };
            SpellCheck.SetIsEnabled(box, true);
            box.Measure(new(Extent, Extent));
            box.Arrange(new(0, 0, Extent, Extent));
            var beforePump = Squiggles(box);
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
            var checkedInBackground = Squiggles(box);
            box.GetSpellingError(0)!.Correct("dog");
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
            var afterCorrect = Squiggles(box);
            box.SpellCheck.IsEnabled = false;
            var afterDisable = Squiggles(box);
            return (beforePump, checkedInBackground, afterCorrect, afterDisable);
        });

        await Assert.That(result.beforePump).IsEqualTo(0);
        await Assert.That(result.checkedInBackground).IsEqualTo(TwoErrors);
        await Assert.That(result.afterCorrect).IsEqualTo(1);
        await Assert.That(result.afterDisable).IsEqualTo(0);
    }

    /// <summary>Placed text draws the mark under the misspelled run in both paragraph directions.</summary>
    /// <param name="direction">The paragraph direction.</param>
    /// <param name="text">The text, including a misspelled word.</param>
    /// <param name="justify">Whether to wrap and justify the first line.</param>
    /// <param name="length">The length of the misspelled word.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FlowDirection.RightToLeft, "the dgo cat", false, 3)]
    [Arguments(FlowDirection.LeftToRight, "the dgo א", false, 3)]
    [Arguments(FlowDirection.LeftToRight, "the אב", false, 2)]
    [Arguments(FlowDirection.LeftToRight, "the dgo cat", true, 3)]
    public async Task PlacedLinesDrawSpellingMarksAtTheWord(FlowDirection direction, string text, bool justify, int length)
    {
        var result = await PopupTests.OnUiThread(ignored =>
        {
            TextServices.Measurer = new FixedAdvanceTextMeasurer();
            var box = SpellCheckTestDictionaries.CreateBox(text);
            box.FlowDirection = direction;
            box.FontSize = PlacedAdvance;
            box.BorderThickness = default;
            box.Padding = default;
            box.TextAlignment = justify ? TextAlignment.Justify : TextAlignment.Left;
            box.TextWrapping = justify ? TextWrapping.Wrap : TextWrapping.NoWrap;
            var width = justify ? JustifiedWidth : Extent;
            box.Measure(new(width, Extent));
            box.Arrange(new(0, 0, width, Extent));
            _ = box.GetSpellingError(SecondWord);
            using var drawing = new DrawingRecorder();
            box.RenderDrawing(drawing);
            var marks = new List<Rect>();
            foreach (var command in drawing.Commands)
            {
                if (command is GeometryDrawCommand { Pen.Brush: SolidColorBrush { Color.R: byte.MaxValue, Color.G: 0, Color.B: 0 } } geometry)
                {
                    marks.Add(geometry.Geometry.Bounds);
                }
            }

            var first = box.GetRectFromCharacterIndex(SecondWord).X;
            var middle = box.GetRectFromCharacterIndex(SecondWord + 1).X;
            return (marks, first, middle);
        });

        await Assert.That(result.marks.Count).IsEqualTo(1);
        await Assert.That(result.marks[0].Width).IsEqualTo(length * PlacedAdvance);
        await Assert.That(result.middle).IsGreaterThan(result.marks[0].Left);
        await Assert.That(result.middle).IsLessThan(result.marks[0].Right);
        await Assert.That(Math.Min(Math.Abs(result.first - result.marks[0].Left), Math.Abs(result.first - result.marks[0].Right))).IsLessThan(PositionTolerance);
    }

    /// <summary>The spelling commands correct and ignore the error at the caret, and are only available there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpellingCommandsActOnTheErrorAtTheCaret()
    {
        var box = SpellCheckTestDictionaries.CreateBox(Sentence);
        box.Select(SecondWord + MiddleCharacter, 0);
        var onWord = EditingCommands.CorrectSpellingError.CanExecute("dog", box);
        EditingCommands.CorrectSpellingError.Execute("dog", box);
        box.Select(0, 0);
        var offWord = EditingCommands.IgnoreSpellingError.CanExecute(null, box);
        box.Text = Sentence;
        box.Select(SecondWord, 0);
        EditingCommands.IgnoreSpellingError.Execute(null, box);

        await Assert.That(onWord).IsTrue();
        await Assert.That(offWord).IsFalse();
        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEmpty();
    }

    /// <summary>A right click on a misspelled word shows its suggestions, a separator, Ignore All and a separator before the clipboard items; a suggestion corrects the word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextMenuOffersSuggestionsAndIgnoreAll()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var box = SpellCheckTestDictionaries.CreateBox("dgo");
            var menu = OpenMenu(box, MouseButton.Right);
            var wiring = menu.Suggestion is { } item && ReferenceEquals(item.Command, EditingCommands.CorrectSpellingError) && ReferenceEquals(item.CommandTarget, box);
            EditingCommands.CorrectSpellingError.Execute(menu.Suggestion?.CommandParameter, box);
            return (menu.Shape, wiring, box.Text);
        });

        await Assert.That(result.Shape).StartsWith("S:dog,");
        await Assert.That(result.Shape).EndsWith(",-,_Ignore All,-,Cu_t,_Copy,_Paste");
        await Assert.That(result.wiring).IsTrue();
        await Assert.That(result.Text).IsEqualTo("dog");
    }

    /// <summary>The menu of a word without suggestions says so with a disabled item, and the menu of a correct word has only the clipboard items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextMenuWithoutSuggestionsAndOverACorrectWord()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var hopeless = OpenMenu(SpellCheckTestDictionaries.CreateBox("zzzzzzzzzzzzzz"), MouseButton.Right);
            var correct = OpenMenu(SpellCheckTestDictionaries.CreateBox("the"), MouseButton.Right);
            return (hopeless.Shape, correct.Shape);
        });

        await Assert.That(result.Item1).IsEqualTo("(no spelling suggestions),-,_Ignore All,-,Cu_t,_Copy,_Paste");
        await Assert.That(result.Item2).IsEqualTo("Cu_t,_Copy,_Paste");
    }

    /// <summary>Counts the squiggles a text box draws.</summary>
    /// <param name="box">The arranged text box.</param>
    /// <returns>The number of red wavy lines.</returns>
    private static int Squiggles(TextBox box)
    {
        _ = box.ApplyTemplate();
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        if (box.Template?.FindName("PART_ContentHost", box) is ScrollViewer { Content: UIElement view })
        {
            view.RenderDrawing(drawing);
        }

        var count = 0;
        foreach (var command in drawing.Commands)
        {
            if (command is GeometryDrawCommand { Pen.Brush: SolidColorBrush { Color.R: byte.MaxValue, Color.G: 0, Color.B: 0 } })
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Clicks a text box in a shown window and describes the menu that opens.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="button">The button to click.</param>
    /// <returns>The shape of the menu, and the first suggestion item.</returns>
    private static (string Shape, MenuItem? Suggestion) OpenMenu(TextBox box, MouseButton button)
    {
        var window = new Window { Width = Extent, Height = Extent, Content = box };
        window.Show();
        window.UpdateLayout();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Position, Position));
        box.DispatchPointerPressed(new(Position, Position), button);
        box.DispatchPointerReleased(new(Position, Position), button);
        var parts = new List<string>();
        var suggestions = new List<MenuItem>();
        if (_lastOpened is { } menu)
        {
            foreach (var element in menu.Items)
            {
                parts.Add(Describe(element));
                if (element is MenuItem { Header: TextBlock } item)
                {
                    suggestions.Add(item);
                }
            }
        }

        _lastOpened = null;
        window.Close();
        return (string.Join(',', parts), suggestions.Count > 0 ? suggestions[0] : null);
    }

    /// <summary>Describes one element of a menu.</summary>
    /// <param name="element">The element.</param>
    /// <returns>A separator is <c>-</c>, a suggestion is <c>S:</c> and its text, and other items are their header.</returns>
    private static string Describe(object element) => element switch
    {
        Separator => "-",
        MenuItem { Header: TextBlock text } => $"S:{text.Text}",
        MenuItem item => item.Header?.ToString() ?? string.Empty,
        _ => element.GetType().Name,
    };
}

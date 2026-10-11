// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies spell checking of a rich text box: positions and ranges of errors, languages of runs, correcting, squiggles and the context menu.</summary>
[NotInParallel]
public sealed class RichTextBoxSpellCheckTests
{
    /// <summary>A sentence with one misspelled word.</summary>
    private const string Sentence = "the dgo cat";

    /// <summary>A short sentence with one misspelled word.</summary>
    private const string ShortSentence = "the dgo";

    /// <summary>The number of errors of the text of the squiggle test.</summary>
    private const int TwoErrors = 2;

    /// <summary>The window extent.</summary>
    private const double Extent = 200;

    /// <summary>The position of the mouse inside the rich text box.</summary>
    private const double Position = 8;

    /// <summary>The offset of the second word of Sentence.</summary>
    private const int SecondWord = 4;

    /// <summary>The offset behind the second word of Sentence.</summary>
    private const int BehindSecondWord = 7;

    /// <summary>The offset of the character after the first space.</summary>
    private const int AfterFirstSpace = 4;

    /// <summary>The offset of a character inside the second word.</summary>
    private const int InsideSecondWord = 5;

    /// <summary>The offset of the first space.</summary>
    private const int FirstSpace = 3;

    /// <summary>The length of "dgo the dgo".</summary>
    private const int DoubledTextLength = 11;

    /// <summary>The language of the second run.</summary>
    private const string German = "de-DE";

    /// <summary>Stores the menu that opened last on this thread.</summary>
    [ThreadStatic]
    private static ContextMenu? _lastOpened;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Initializes static members of the <see cref="RichTextBoxSpellCheckTests"/> class, which watches the menus that open.</summary>
    static RichTextBoxSpellCheckTests() =>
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

    /// <summary>The error and its range are found through the position of any character of the word, and not through other positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorsAreFoundThroughPositions()
    {
        var box = CreateBox(Sentence);
        var start = TextStart(box);
        var inside = start.GetPositionAtOffset(InsideSecondWord)!;
        var first = start.GetPositionAtOffset(1)!;
        var space = start.GetPositionAtOffset(FirstSpace)!;

        await Assert.That(box.GetSpellingError(inside)).IsNotNull();
        await Assert.That(box.GetSpellingErrorRange(inside)!.Text).IsEqualTo("dgo");
        await Assert.That(box.GetSpellingError(first)).IsNull();
        await Assert.That(box.GetSpellingErrorRange(first)).IsNull();
        await Assert.That(box.GetSpellingErrorRange(space)).IsNull();
    }

    /// <summary>The direction of the position says which character is looked at: the one behind it or the one before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionDirectionSelectsTheCharacter()
    {
        var box = CreateBox(Sentence);
        var start = TextStart(box);
        var wordStartForward = start.GetPositionAtOffset(SecondWord, LogicalDirection.Forward)!;
        var wordStartBackward = start.GetPositionAtOffset(SecondWord, LogicalDirection.Backward)!;
        var wordEndBackward = start.GetPositionAtOffset(BehindSecondWord, LogicalDirection.Backward)!;
        var wordEndForward = start.GetPositionAtOffset(BehindSecondWord, LogicalDirection.Forward)!;

        await Assert.That(box.GetSpellingError(wordStartForward)).IsNotNull();
        await Assert.That(box.GetSpellingError(wordStartBackward)).IsNull();
        await Assert.That(box.GetSpellingError(wordEndBackward)).IsNotNull();
        await Assert.That(box.GetSpellingError(wordEndForward)).IsNull();
    }

    /// <summary>The next error is found in both directions, from a position inside the error too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NextErrorPositionFollowsTheDirection()
    {
        var box = CreateBox("dgo the dgo");
        var start = TextStart(box);
        var forward = box.GetNextSpellingErrorPosition(start.GetPositionAtOffset(1)!, LogicalDirection.Forward)!;
        var afterFirst = box.GetNextSpellingErrorPosition(start.GetPositionAtOffset(AfterFirstSpace)!, LogicalDirection.Forward)!;
        var backward = box.GetNextSpellingErrorPosition(start.GetPositionAtOffset(DoubledTextLength)!, LogicalDirection.Backward)!;
        var none = box.GetNextSpellingErrorPosition(start.GetPositionAtOffset(DoubledTextLength)!, LogicalDirection.Forward);

        await Assert.That(new TextRange(start, forward).Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(afterFirst, afterFirst.GetPositionAtOffset(FirstSpace)!).Text).IsEqualTo("dgo");
        await Assert.That(new TextRange(start, backward).Text).IsEqualTo("dgo the ");
        await Assert.That(none).IsNull();
    }

    /// <summary>Each run is checked in its own language, and a language without a dictionary is not checked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunsAreCheckedInTheirOwnLanguage()
    {
        var german = new Run("teh") { Language = XmlLanguage.GetLanguage(German) };
        var box = new RichTextBox(new FlowDocument(new Paragraph { Inlines = { new Run("teh "), german } }));
        SpellCheck.SetIsEnabled(box, true);
        var start = TextStart(box);
        var inFirst = box.GetSpellingErrorRange(start.GetPositionAtOffset(1)!);
        var inSecond = box.GetSpellingErrorRange(start.GetPositionAtOffset(AfterFirstSpace + 1)!);
        german.Language = XmlLanguage.GetLanguage(SpellCheckTestDictionaries.English);
        var inSecondNow = box.GetSpellingErrorRange(TextStart(box).GetPositionAtOffset(AfterFirstSpace + 1)!);

        await Assert.That(inFirst!.Text).IsEqualTo("teh");
        await Assert.That(inSecond).IsNull();
        await Assert.That(inSecondNow!.Text).IsEqualTo("teh");
    }

    /// <summary>The language of the rich text box is the language of runs that set none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageOfTheBoxIsInheritedByRuns()
    {
        var box = CreateBox(ShortSentence);
        var start = TextStart(box);
        var english = box.GetSpellingError(start.GetPositionAtOffset(SecondWord + 1)!) is not null;
        box.Language = XmlLanguage.GetLanguage("qq-QQ");
        var unknown = box.GetSpellingError(start.GetPositionAtOffset(SecondWord + 1)!) is not null;

        await Assert.That(english).IsTrue();
        await Assert.That(unknown).IsFalse();
    }

    /// <summary>The suggestions name the intended word, and Correct replaces the word as one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorrectReplacesTheWordAsOneUndoUnit()
    {
        var box = CreateBox(Sentence);
        var error = box.GetSpellingError(TextStart(box).GetPositionAtOffset(InsideSecondWord)!)!;
        var first = SpellCheckTestDictionaries.FirstSuggestion(error);
        error.Correct("dog");
        var corrected = (PlainText(box), Errors: box.GetNextSpellingErrorPosition(TextStart(box), LogicalDirection.Forward));
        _ = box.Undo();
        var undone = PlainText(box);

        await Assert.That(first).IsEqualTo("dog");
        await Assert.That(corrected.Item1).IsEqualTo("the dog cat");
        await Assert.That(corrected.Errors).IsNull();
        await Assert.That(undone).IsEqualTo(Sentence);
    }

    /// <summary>IgnoreAll hides the word everywhere in the rich text box, and typing a new misspelled word reports it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoreAllAndEdits()
    {
        var box = CreateBox("dgo the dgo");
        var start = TextStart(box);
        box.GetSpellingError(start)!.IgnoreAll();
        var ignored = box.GetNextSpellingErrorPosition(start, LogicalDirection.Forward);
        box.AppendText(" wrld");
        var typed = box.GetNextSpellingErrorPosition(TextStart(box), LogicalDirection.Forward)!;

        await Assert.That(ignored).IsNull();
        await Assert.That(box.GetSpellingErrorRange(typed)!.Text).IsEqualTo("wrld");
    }

    /// <summary>A position of another document is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsOfAnotherDocumentAreRejected()
    {
        var box = CreateBox(ShortSentence);
        var other = new RichTextBox(new FlowDocument(new Paragraph(new Run(ShortSentence))));

        await Assert.That(() => box.GetSpellingError(TextStart(other))).Throws<ArgumentException>();
        await Assert.That(() => box.GetSpellingErrorRange(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => box.GetNextSpellingErrorPosition(TextStart(other), LogicalDirection.Forward)).Throws<ArgumentException>();
    }

    /// <summary>Squiggles are drawn after the background check, one under each error, and not any more once the word is corrected or the checking is disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SquigglesFollowTheErrors()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var box = new RichTextBox(new FlowDocument(new Paragraph(new Run("dgo the wrld"))));
            SpellCheck.SetIsEnabled(box, true);
            box.Measure(new(Extent, Extent));
            box.Arrange(new(0, 0, Extent, Extent));
            var beforePump = Squiggles(box);
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
            var afterPump = Squiggles(box);
            box.GetSpellingError(TextStart(box))!.Correct("dog");
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
            var afterCorrect = Squiggles(box);
            box.SpellCheck.IsEnabled = false;
            var afterDisable = Squiggles(box);
            return (beforePump, afterPump, afterCorrect, afterDisable);
        });

        await Assert.That(result.beforePump).IsEqualTo(0);
        await Assert.That(result.afterPump).IsEqualTo(TwoErrors);
        await Assert.That(result.afterCorrect).IsEqualTo(1);
        await Assert.That(result.afterDisable).IsEqualTo(0);
    }

    /// <summary>A right click on a misspelled word of a rich text box shows its suggestions and Ignore All before the clipboard items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextMenuOffersSuggestionsAndIgnoreAll()
    {
        var shape = await PopupTests.OnUiThread(static _ =>
        {
            var box = new RichTextBox(new FlowDocument(new Paragraph(new Run("dgo"))));
            SpellCheck.SetIsEnabled(box, true);
            return OpenMenuShape(box);
        });

        await Assert.That(shape).StartsWith("S:dog,");
        await Assert.That(shape).EndsWith(",-,_Ignore All,-,Cu_t,_Copy,_Paste");
    }

    /// <summary>Gets the position of the first character of the text.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The position inside the first run.</returns>
    private static TextPointer TextStart(RichTextBox box) => box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetPositionAtOffset(0, LogicalDirection.Forward)!;

    /// <summary>Gets the text of the document without the final paragraph break.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The text.</returns>
    private static string PlainText(RichTextBox box) => new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.TrimEnd('\r', '\n');

    /// <summary>Creates a rich text box with one paragraph and spell checking.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox CreateBox(string text)
    {
        var box = new RichTextBox(new FlowDocument(new Paragraph(new Run(text))));
        SpellCheck.SetIsEnabled(box, true);
        return box;
    }

    /// <summary>Counts the squiggles the view of a rich text box draws.</summary>
    /// <param name="box">The arranged rich text box.</param>
    /// <returns>The number of red wavy lines.</returns>
    private static int Squiggles(RichTextBox box)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderView(box, drawing);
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

    /// <summary>Clicks a rich text box in a shown window and describes the menu that opens.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The elements of the menu: separators are <c>-</c> and suggestions start with <c>S:</c>.</returns>
    private static string OpenMenuShape(RichTextBox box)
    {
        var window = new Window { Width = Extent, Height = Extent, Content = box };
        window.Show();
        window.UpdateLayout();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Position, Position));
        _lastOpened = null;
        box.DispatchPointerPressed(new(Position, Position), MouseButton.Right);
        box.DispatchPointerReleased(new(Position, Position), MouseButton.Right);
        var parts = new List<string>();
        if (_lastOpened is { } menu)
        {
            foreach (var element in menu.Items)
            {
                parts.Add(element switch
                {
                    Separator => "-",
                    MenuItem { Header: TextBlock text } => $"S:{text.Text}",
                    MenuItem item => item.Header?.ToString() ?? string.Empty,
                    _ => element.GetType().Name,
                });
            }
        }

        window.Close();
        _lastOpened = null;
        return string.Join(',', parts);
    }
}

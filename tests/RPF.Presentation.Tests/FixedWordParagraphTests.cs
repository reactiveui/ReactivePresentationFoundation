// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the word and paragraph units of the text of a fixed document: the word and the paragraph around a position (a double and a triple click), and the
/// moves by word and by paragraph (the keyboard selection commands). They work on <c>ITextPointer</c> positions as WPF's text editor does, so they read only
/// the text near the position, and a move by word stops at the end of a paragraph before it enters the next one. The document has three pages: the first has a
/// paragraph of two lines and a paragraph of one line, the second a paragraph of two lines and the third a paragraph of one line.
/// </summary>
[NotInParallel]
public sealed class FixedWordParagraphTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 300;

    /// <summary>The width of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    private const double ViewerHeight = 700;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstTop = 10;

    /// <summary>The top of the second line of a paragraph.</summary>
    private const double SecondTop = 24;

    /// <summary>The top of a paragraph that follows another one.</summary>
    private const double ParagraphTop = 100;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of pages of the long document.</summary>
    private const int LongPages = 12;

    /// <summary>The number of pages next to the page of a position, which a move to the next or previous paragraph may read.</summary>
    private const int NeighbourPages = 2;

    /// <summary>The index of the last page.</summary>
    private const int LastPage = 2;

    /// <summary>The number of words of the first paragraph.</summary>
    private const int WordsOfFirstParagraph = 4;

    /// <summary>The number of moves to the next word that go from the first word of the first paragraph into the second paragraph.</summary>
    private const int NextWordSteps = 5;

    /// <summary>The number of moves to the previous word that go from the last word of the second paragraph to the end of the first one.</summary>
    private const int PreviousWordSteps = 3;

    /// <summary>The name of the movement to the next word.</summary>
    private const string NextWord = "NextWord";

    /// <summary>The name of the movement to the previous word.</summary>
    private const string PreviousWord = "PreviousWord";

    /// <summary>The name of the movement to the next paragraph.</summary>
    private const string NextParagraph = "NextParagraph";

    /// <summary>The name of the movement to the previous paragraph.</summary>
    private const string PreviousParagraph = "PreviousParagraph";

    /// <summary>The text around the position at the start of the second paragraph.</summary>
    private const string SecondParagraphStart = "|BC DE";

    /// <summary>The page of the long document that the positions are on.</summary>
    private const int MiddlePage = 6;

    /// <summary>The index of the second run of a page.</summary>
    private const int SecondRun = 1;

    /// <summary>The index of the third run of a page.</summary>
    private const int ThirdRun = 2;

    /// <summary>The number of characters of the first run of the first page, with the space that ends it.</summary>
    private const int FirstRunLength = 6;

    /// <summary>The number of characters of the second run of the first page.</summary>
    private const int SecondRunLength = 5;

    /// <summary>The offset of the position inside the first word of a run.</summary>
    private const int InsideFirstWord = 1;

    /// <summary>The offset of the position inside the second word of a run.</summary>
    private const int InsideSecondWord = 4;

    /// <summary>The offset of the position inside the last word of a run.</summary>
    private const int InsideLastWord = 4;

    /// <summary>The binding flags of the members that the tests reach.</summary>
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The namespace of the internal types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the interface of the positions.</summary>
    private const string PointerInterface = "ITextPointer";

    /// <summary>The name of the movements.</summary>
    private const string MovementType = "FixedTextMovement";

    /// <summary>The name of the method that gives the word around a position.</summary>
    private const string WordRangeMethod = "GetWordRange";

    /// <summary>The name of the method that gives the paragraph around a position.</summary>
    private const string ParagraphRangeMethod = "GetParagraphRange";

    /// <summary>The name of the property that holds the start of a range.</summary>
    private const string StartName = "Start";

    /// <summary>The name of the property that holds the end of a range.</summary>
    private const string EndName = "End";

    /// <summary>The marker that shows where a position is in the text of its run.</summary>
    private const string Caret = "|";

    /// <summary>The text of the paragraph of the first two lines of the first page.</summary>
    private const string FirstParagraph = "AB CD DE AB";

    /// <summary>The text of the second paragraph of the first page.</summary>
    private const string SecondParagraph = "BC DE";

    /// <summary>The text of the paragraph of the two lines of the second page.</summary>
    private const string ThirdParagraph = "CD AB EA BD";

    /// <summary>The text of the paragraph of the third page.</summary>
    private const string FourthParagraph = "AB";

    /// <summary>The text of the first line of the second page.</summary>
    private const string SecondPageFirstLine = "CD AB";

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
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The word range of a position inside a word is the word and the white space that follows it, in the line of the position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheWordRangeIsTheWordWithItsTrailingSpace()
    {
        var container = Container(Host());

        var inFirst = Invoke(container, WordRangeMethod, Place(container, 0, 0, InsideFirstWord))!;
        var inSecond = Invoke(container, WordRangeMethod, Place(container, 0, 0, InsideSecondWord))!;
        var inSecondLine = Invoke(container, WordRangeMethod, Place(container, 0, SecondRun, InsideFirstWord))!;
        var inLast = Invoke(container, WordRangeMethod, Place(container, 0, SecondRun, InsideLastWord))!;

        await Assert.That(TextOf(container, inFirst)).IsEqualTo("AB ");
        await Assert.That(TextOf(container, inSecond)).IsEqualTo("CD ");
        await Assert.That(TextOf(container, inSecondLine)).IsEqualTo("DE ");
        await Assert.That(TextOf(container, inLast)).IsEqualTo("AB");
    }

    /// <summary>The word range of the position at the end of a paragraph is empty, so a click after the last word selects nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheWordRangeAtTheEndOfAParagraphIsNothing()
    {
        var container = Container(Host());

        var atEnd = Invoke(container, WordRangeMethod, Place(container, 0, SecondRun, SecondRunLength));

        await Assert.That(atEnd).IsNull();
    }

    /// <summary>The word range of every character is a word of the text of its paragraph, and the words of a paragraph follow one another without a gap.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheWordRangesOfAParagraphTileItsText()
    {
        var container = Container(Host());
        var words = new List<string>();

        for (var offset = 0; offset < FirstRunLength; offset++)
        {
            AddWord(words, container, Place(container, 0, 0, offset));
        }

        for (var offset = 0; offset < SecondRunLength; offset++)
        {
            AddWord(words, container, Place(container, 0, SecondRun, offset));
        }

        await Assert.That(string.Concat(words)).IsEqualTo("AB CD DE AB");
        await Assert.That(words.Count).IsEqualTo(WordsOfFirstParagraph);
    }

    /// <summary>The paragraph range of a position in either line of a paragraph is the whole paragraph, with its lines joined, and no more.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheParagraphRangeIsTheWholeParagraph()
    {
        var container = Container(Host());

        var inFirstLine = Invoke(container, ParagraphRangeMethod, Place(container, 0, 0, InsideSecondWord))!;
        var inSecondLine = Invoke(container, ParagraphRangeMethod, Place(container, 0, SecondRun, InsideFirstWord))!;
        var inNext = Invoke(container, ParagraphRangeMethod, Place(container, 0, ThirdRun, InsideFirstWord))!;
        var onNextPage = Invoke(container, ParagraphRangeMethod, Place(container, 1, SecondRun, InsideFirstWord))!;
        var onLastPage = Invoke(container, ParagraphRangeMethod, Place(container, LastPage, 0, InsideFirstWord))!;

        await Assert.That(TextOf(container, inFirstLine)).IsEqualTo(FirstParagraph);
        await Assert.That(TextOf(container, inSecondLine)).IsEqualTo(FirstParagraph);
        await Assert.That(TextOf(container, inNext)).IsEqualTo(SecondParagraph);
        await Assert.That(TextOf(container, onNextPage)).IsEqualTo(ThirdParagraph);
        await Assert.That(TextOf(container, onLastPage)).IsEqualTo(FourthParagraph);
    }

    /// <summary>
    /// The paragraphs of a page that the viewer never showed are told apart, because the page is laid out when its text is read, as WPF's text builder lays
    /// out each page that it reads.
    /// </summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheParagraphsOfAPageThatTheViewerNeverShowedAreApart()
    {
        var pages = new UIElement[LongPages][];
        for (var index = 0; index < LongPages - 1; index++)
        {
            pages[index] = [Label(FourthParagraph, FirstTop)];
        }

        pages[LongPages - 1] = [Label(SecondPageFirstLine, FirstTop), Label(SecondParagraph, ParagraphTop)];
        var container = Container(HostPages(pages));

        var first = Invoke(container, ParagraphRangeMethod, Place(container, LongPages - 1, 0, InsideFirstWord))!;
        var second = Invoke(container, ParagraphRangeMethod, Place(container, LongPages - 1, SecondRun, InsideFirstWord))!;

        await Assert.That(TextOf(container, first)).IsEqualTo(SecondPageFirstLine);
        await Assert.That(TextOf(container, second)).IsEqualTo(SecondParagraph);
    }

    /// <summary>The paragraph range stands between two positions of the container that are frozen.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheParagraphRangeHoldsFrozenPositions()
    {
        var container = Container(Host());

        var range = Invoke(container, ParagraphRangeMethod, Place(container, 0, ThirdRun, InsideFirstWord))!;

        await Assert.That((bool)Prop(Read(range, StartName), PointerInterface, "IsFrozen")!).IsTrue();
        await Assert.That((bool)Prop(Read(range, EndName), PointerInterface, "IsFrozen")!).IsTrue();
        await Assert.That(Prop(Read(range, StartName), PointerInterface, "TextContainer")).IsSameReferenceAs(container);
    }

    /// <summary>The next word moves from word to word, stops at the end of the paragraph, and the following move goes into the next paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextWordStopsAtTheEndOfAParagraph()
    {
        var container = Container(Host());
        var position = Place(container, 0, 0, InsideFirstWord);
        var steps = new List<string>();

        for (var step = 0; step < NextWordSteps; step++)
        {
            position = MoveBy(container, position, NextWord);
            steps.Add(Around(position));
        }

        await Assert.That(steps[0]).IsEqualTo("AB |CD DE AB");
        await Assert.That(steps[1]).IsEqualTo("AB CD |DE AB");
        await Assert.That(steps[2]).IsEqualTo("AB CD DE |AB");
        await Assert.That(steps[3]).IsEqualTo("AB CD DE AB|");
        await Assert.That(steps[4]).IsEqualTo(SecondParagraphStart);
    }

    /// <summary>The previous word moves from word to word and, from the start of a paragraph, goes to the end of the paragraph before it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePreviousWordStopsAtTheEndOfTheParagraphBefore()
    {
        var container = Container(Host());
        var position = Place(container, 0, ThirdRun, InsideSecondWord);
        var steps = new List<string>();

        for (var step = 0; step < PreviousWordSteps; step++)
        {
            position = MoveBy(container, position, PreviousWord);
            steps.Add(Around(position));
        }

        await Assert.That(steps[0]).IsEqualTo("BC |DE");
        await Assert.That(steps[1]).IsEqualTo(SecondParagraphStart);
        await Assert.That(steps[2]).IsEqualTo("AB CD DE AB|");
    }

    /// <summary>The next word from the last word of the last page stays at the end of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextWordStaysAtTheEndOfTheDocument()
    {
        var container = Container(Host());

        var end = MoveBy(container, Place(container, LastPage, 0, InsideFirstWord), NextWord);
        var again = MoveBy(container, end, NextWord);

        await Assert.That(Around(end)).IsEqualTo("AB|");
        await Assert.That(Around(again)).IsEqualTo("AB|");
    }

    /// <summary>The next paragraph goes to the start of the next paragraph, over the end of a page, and from the last paragraph to the end of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextParagraphGoesToTheStartOfTheNextParagraph()
    {
        var container = Container(Host());

        var second = MoveBy(container, Place(container, 0, SecondRun, InsideFirstWord), NextParagraph);
        var third = MoveBy(container, second, NextParagraph);
        var fourth = MoveBy(container, third, NextParagraph);
        var end = MoveBy(container, fourth, NextParagraph);

        await Assert.That(Around(second)).IsEqualTo(SecondParagraphStart);
        await Assert.That(Around(third)).IsEqualTo("|CD AB EA BD");
        await Assert.That(Around(fourth)).IsEqualTo("|AB");
        await Assert.That(Around(end)).IsEqualTo("AB|");
    }

    /// <summary>The previous paragraph goes to the start of the paragraph, then of the paragraph before it, and stays at the start of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePreviousParagraphGoesToTheStartOfTheParagraph()
    {
        var container = Container(Host());

        var startOfThird = MoveBy(container, Place(container, 1, SecondRun, InsideFirstWord), PreviousParagraph);
        var startOfSecond = MoveBy(container, startOfThird, PreviousParagraph);
        var startOfFirst = MoveBy(container, startOfSecond, PreviousParagraph);
        var stays = MoveBy(container, startOfFirst, PreviousParagraph);

        await Assert.That(Around(startOfThird)).IsEqualTo("|CD AB EA BD");
        await Assert.That(Around(startOfSecond)).IsEqualTo(SecondParagraphStart);
        await Assert.That(Around(startOfFirst)).IsEqualTo("|AB CD DE AB");
        await Assert.That(Around(stays)).IsEqualTo("|AB CD DE AB");
    }

    /// <summary>A unit that is asked on one page does not read the other pages of the document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AUnitReadsOnlyThePagesAroundThePosition()
    {
        var container = Container(HostLong());
        var position = Place(container, MiddlePage, 0, InsideFirstWord);
        var before = PagesRead(container);

        _ = Invoke(container, WordRangeMethod, position);
        _ = Invoke(container, ParagraphRangeMethod, position);
        _ = MoveBy(container, position, NextWord);
        _ = MoveBy(container, position, PreviousWord);
        var afterWithinThePage = PagesRead(container);
        _ = MoveBy(container, position, NextParagraph);
        _ = MoveBy(container, position, PreviousParagraph);

        await Assert.That(before).IsLessThan(LongPages);
        await Assert.That(afterWithinThePage).IsEqualTo(before);
        await Assert.That(PagesRead(container)).IsLessThanOrEqualTo(before + NeighbourPages);
    }

    /// <summary>The move to the next word ends where the word range of the position ends.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AWordMoveAndAWordRangeAgreeOnTheNextWordStart()
    {
        var container = Container(Host());
        var position = Place(container, 0, 0, InsideFirstWord);

        var moved = MoveBy(container, position, NextWord);
        var word = Invoke(container, WordRangeMethod, position)!;

        await Assert.That((int)Call(Read(word, EndName), PointerInterface, "CompareTo", moved)!).IsEqualTo(0);
    }

    /// <summary>Reads the number of pages whose text the container has read.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The number of pages.</returns>
    private static int PagesRead(object container) => ((IDictionary)container.GetType().GetField("_pages", Members)!.GetValue(container)!).Count;

    /// <summary>Adds the text of the word at a position to a list.</summary>
    /// <param name="words">The words so far; the word is added when it differs from the last one.</param>
    /// <param name="container">The container.</param>
    /// <param name="position">The position.</param>
    private static void AddWord(List<string> words, object container, object position)
    {
        var word = TextOf(container, Invoke(container, WordRangeMethod, position)!);
        if (words.Count == 0 || words[^1] != word)
        {
            words.Add(word);
        }
    }

    /// <summary>Gives the text of the run around a position with a marker where the position is.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The text before the position in its run, the marker and the text after it.</returns>
    private static string Around(object position) =>
        (string)Call(position, PointerInterface, "GetTextInRun", LogicalDirection.Backward)! + Caret + (string)Call(position, PointerInterface, "GetTextInRun", LogicalDirection.Forward)!;

    /// <summary>Moves a position by a movement.</summary>
    /// <param name="container">The container.</param>
    /// <param name="position">The position.</param>
    /// <param name="movement">The name of the movement.</param>
    /// <returns>The new position.</returns>
    private static object MoveBy(object container, object position, string movement) =>
        Invoke(container, "Move", position, Enum.Parse(FrameworkType(MovementType), movement))!;

    /// <summary>Gets the text of a range.</summary>
    /// <param name="container">The container.</param>
    /// <param name="range">The range.</param>
    /// <returns>The text.</returns>
    private static string TextOf(object container, object range) => (string)Invoke(container, "GetText", range)!;

    /// <summary>Creates a position of a place.</summary>
    /// <param name="container">The container.</param>
    /// <param name="page">The page index.</param>
    /// <param name="run">The index of the run on the page.</param>
    /// <param name="offset">The offset in the run.</param>
    /// <returns>The frozen position.</returns>
    private static object Place(object container, int page, int run, int offset) =>
        Invoke(container, "CreateFrozenPointer", Activator.CreateInstance(FrameworkType("FixedTextPosition"), page, run, offset)!)!;

    /// <summary>Reads a property of an internal object.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object Read(object instance, string name) => instance.GetType().GetProperty(name, Members)!.GetValue(instance)!;

    /// <summary>Reads a property of an internal interface.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Prop(object instance, string type, string name) => FrameworkType(type).GetProperty(name, Members)!.GetValue(instance);

    /// <summary>Calls a method of an internal interface.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Call(object instance, string type, string name, params object[] arguments)
    {
        foreach (var candidate in FrameworkType(type).GetMethods(Members))
        {
            if (candidate.Name == name && Fits(candidate, arguments))
            {
                return candidate.Invoke(instance, arguments);
            }
        }

        throw new MissingMethodException(type, name);
    }

    /// <summary>Calls a method of an internal object, choosing the overload whose parameters take the arguments.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object instance, string name, params object[] arguments)
    {
        foreach (var candidate in instance.GetType().GetMethods(Members))
        {
            if (candidate.Name == name && Fits(candidate, arguments))
            {
                return candidate.Invoke(instance, arguments);
            }
        }

        throw new MissingMethodException(instance.GetType().Name, name);
    }

    /// <summary>Tells whether the parameters of a method take the arguments.</summary>
    /// <param name="method">The method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>True when the numbers match and each argument is of the type of its parameter.</returns>
    private static bool Fits(MethodInfo method, object[] arguments)
    {
        var parameters = method.GetParameters();
        if (parameters.Length != arguments.Length)
        {
            return false;
        }

        for (var index = 0; index < parameters.Length; index++)
        {
            if (!parameters[index].ParameterType.IsInstanceOfType(arguments[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds an internal type of the text object model.</summary>
    /// <param name="name">The name without the namespace.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(DocumentsNamespace + name, true)!;

    /// <summary>Gets the text container of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) => ((IServiceProvider)viewer.Document!).GetService(FrameworkType("FixedTextContainer"))!;

    /// <summary>Creates a glyph run element of a test page.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs Label(string text, double top)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }

    /// <summary>Hosts the three page document in a viewer and lays it out.</summary>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host() => HostPages(
        [Label("AB CD", FirstTop), Label("DE AB", SecondTop), Label("BC DE", ParagraphTop)],
        [Label(SecondPageFirstLine, FirstTop), Label("EA BD", SecondTop)],
        [Label("AB", FirstTop)]);

    /// <summary>Hosts a document of many pages of one paragraph in a viewer and lays it out.</summary>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostLong()
    {
        var pages = new UIElement[LongPages][];
        for (var index = 0; index < LongPages; index++)
        {
            pages[index] = [Label("AB CD", FirstTop), Label("DE AB", SecondTop)];
        }

        return HostPages(pages);
    }

    /// <summary>Hosts a document of pages in a viewer and lays it out.</summary>
    /// <param name="pages">The elements of each page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer HostPages(params UIElement[][] pages)
    {
        var document = new FixedDocument();
        foreach (var elements in pages)
        {
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            foreach (var element in elements)
            {
                _ = page.Children.Add(element);
            }

            _ = document.Pages.Add(new PageContent { Child = page });
        }

        var viewer = new DocumentViewer { Document = document };
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            grid.InvalidateMeasure();
            grid.Measure(new(ViewerWidth, ViewerHeight));
            grid.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            grid.UpdateLayout();
        }

        return viewer;
    }
}
#endif

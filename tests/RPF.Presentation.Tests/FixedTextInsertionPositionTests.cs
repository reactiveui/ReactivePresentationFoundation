// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the insertion positions of the fixed text model: where a caret may stop in the symbols of a page, as the text schema of WPF decides, and how a
/// position moves to the closest or to the next one in the positions of a fixed document and of a document sequence.
/// </summary>
[NotInParallel]
public sealed class FixedTextInsertionPositionTests
{
    /// <summary>The namespace of the internal text object model types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the interface of the positions.</summary>
    private const string PointerInterface = "ITextPointer";

    /// <summary>The name of the interface of the containers.</summary>
    private const string ContainerInterface = "ITextContainer";

    /// <summary>The name of the property that gives the first position of a container.</summary>
    private const string StartProperty = "Start";

    /// <summary>The name of the property that gives the number of symbols of a container.</summary>
    private const string SymbolCountProperty = "SymbolCount";

    /// <summary>The name of the property that tells whether a position is at an insertion position.</summary>
    private const string IsAtInsertionProperty = "IsAtInsertionPosition";

    /// <summary>The name of the method that moves a position to the closest insertion position.</summary>
    private const string MoveToInsertionMethod = "MoveToInsertionPosition";

    /// <summary>The name of the method that moves a position to the next insertion position.</summary>
    private const string MoveToNextInsertionMethod = "MoveToNextInsertionPosition";

    /// <summary>The name of the method that gives the next insertion position.</summary>
    private const string GetNextInsertionMethod = "GetNextInsertionPosition";

    /// <summary>The name of the method that gives the closest insertion position.</summary>
    private const string GetInsertionMethod = "GetInsertionPosition";

    /// <summary>The name of the method that creates a position.</summary>
    private const string CreatePointerMethod = "CreatePointer";

    /// <summary>The name of the method that gives the distance to another position.</summary>
    private const string OffsetMethod = "GetOffsetToPosition";

    /// <summary>The name of the method that tells what is next to a position.</summary>
    private const string ContextMethod = "GetPointerContext";

    /// <summary>The name of the method that gives the text next to a position.</summary>
    private const string GetTextMethod = "GetTextInRun";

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

    /// <summary>The distance between the tops of two lines that do not make one paragraph.</summary>
    private const double ParagraphPitch = 80;

    /// <summary>The top of the image of the test page.</summary>
    private const double ImageTop = 100;

    /// <summary>The size of the image of the test page.</summary>
    private const double ImageSize = 40;

    /// <summary>The number of pixels along an edge of the test bitmap.</summary>
    private const int BitmapEdge = 2;

    /// <summary>The resolution of the test bitmap in dots per inch.</summary>
    private const double Dpi = 96;

    /// <summary>The number of bytes in the pixels of the test bitmap.</summary>
    private const int BitmapBytes = 16;

    /// <summary>The number of bytes in a row of the test bitmap.</summary>
    private const int BitmapStride = 8;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The offset of the first character of a one paragraph page: the starts of the section, the paragraph and the run.</summary>
    private const int TextStart = 3;

    /// <summary>The offset behind the last character of the one paragraph test page, which has three characters.</summary>
    private const int TextEnd = 6;

    /// <summary>The offset of the gap between the two paragraphs of the two paragraph page.</summary>
    private const int Gap = 8;

    /// <summary>The offset of the first character of the second paragraph of the two paragraph page.</summary>
    private const int SecondParagraphText = 10;

    /// <summary>The offset of the second character of the second paragraph of the two paragraph page.</summary>
    private const int SecondParagraphMiddle = 11;

    /// <summary>The offset behind the last character of the second paragraph of the two paragraph page.</summary>
    private const int SecondParagraphEnd = 13;

    /// <summary>The number of symbols of the two paragraph page.</summary>
    private const int TwoParagraphSymbols = 16;

    /// <summary>The offset in the middle of the text of the one paragraph page.</summary>
    private const int TextMiddle = 4;

    /// <summary>The offset of the link text of a page with a hyperlink: the starts of the section, the paragraph, the link and the run.</summary>
    private const int LinkTextStart = 4;

    /// <summary>The offset behind the last character of the link text.</summary>
    private const int LinkTextEnd = 7;

    /// <summary>The offset after the end of the link.</summary>
    private const int AfterLink = 9;

    /// <summary>The offset between the start of the paragraph and the start of the link or of the image.</summary>
    private const int BeforeObject = 2;

    /// <summary>The offset after the image container, before the end of the paragraph.</summary>
    private const int AfterImage = 5;

    /// <summary>The offset between the two code units of the surrogate pair of the test text.</summary>
    private const int InsidePair = TextStart + 2;

    /// <summary>The offset behind the surrogate pair of the test text, which is the first character, the pair of two code units and the last character.</summary>
    private const int AfterPair = TextStart + 3;

    /// <summary>The offset behind the last character of the test text with the surrogate pair.</summary>
    private const int AfterLastCharacter = TextStart + 4;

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

    /// <summary>In a one paragraph page a caret stops only inside the run: between its characters and at both ends, not between the tags of the section, the paragraph and the run.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OnlyThePositionsInTheRunAreInsertionPositions()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));

        await Assert.That(InsertionOffsets(container)).IsEqualTo("3,4,5,6");
    }

    /// <summary>From the edges of the page the closest insertion position is the first and the last position of the text, whichever direction is asked for.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheClosestInsertionPositionIsInsideTheRun()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Invoke(start, PointerInterface, CreatePointerMethod, (int)Prop(container, ContainerInterface, SymbolCountProperty)!, LogicalDirection.Forward)!;
        var forward = Invoke(start, PointerInterface, CreatePointerMethod)!;
        var backward = Invoke(end, PointerInterface, CreatePointerMethod)!;

        await Assert.That((bool)Invoke(forward, PointerInterface, MoveToInsertionMethod, LogicalDirection.Forward)!).IsTrue();
        await Assert.That(OffsetOf(start, forward)).IsEqualTo(TextStart);
        await Assert.That((bool)Invoke(backward, PointerInterface, MoveToInsertionMethod, LogicalDirection.Backward)!).IsTrue();
        await Assert.That(OffsetOf(start, backward)).IsEqualTo(TextEnd);
        await Assert.That((bool)Invoke(forward, PointerInterface, MoveToInsertionMethod, LogicalDirection.Forward)!).IsFalse();
        await Assert.That(OffsetOf(start, Invoke(start, PointerInterface, GetInsertionMethod, LogicalDirection.Backward)!)).IsEqualTo(TextStart);
        var frozen = Invoke(forward, PointerInterface, "GetFrozenPointer", LogicalDirection.Forward)!;
        await Assert.That(ThrownBy(frozen, MoveToInsertionMethod, LogicalDirection.Forward)).IsEqualTo(typeof(InvalidOperationException));
    }

    /// <summary>The next insertion position is the next character, and none is found before the first or after the last one, which leaves the position where it was.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNextInsertionPositionIsTheNextCharacter()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var middle = Invoke(start, PointerInterface, CreatePointerMethod, TextMiddle, LogicalDirection.Forward)!;
        var last = Invoke(start, PointerInterface, CreatePointerMethod, TextEnd, LogicalDirection.Forward)!;
        var first = Invoke(start, PointerInterface, CreatePointerMethod, TextStart, LogicalDirection.Forward)!;

        await Assert.That(OffsetOf(start, Invoke(middle, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)!)).IsEqualTo(TextMiddle + 1);
        await Assert.That(OffsetOf(start, Invoke(middle, PointerInterface, GetNextInsertionMethod, LogicalDirection.Backward)!)).IsEqualTo(TextStart);
        await Assert.That(Invoke(last, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)).IsNull();
        await Assert.That(Invoke(first, PointerInterface, GetNextInsertionMethod, LogicalDirection.Backward)).IsNull();
        await Assert.That((bool)Invoke(last, PointerInterface, MoveToNextInsertionMethod, LogicalDirection.Forward)!).IsFalse();
        await Assert.That(OffsetOf(start, last)).IsEqualTo(TextEnd);
        await Assert.That((bool)Prop(Invoke(middle, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)!, PointerInterface, "IsFrozen")!).IsTrue();
    }

    /// <summary>Between two paragraphs the direction decides the closest insertion position, and the next one crosses the paragraph break.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BetweenParagraphsTheDirectionDecidesTheInsertionPosition()
    {
        var container = Container(Host([Label("AAA", FirstTop), Label("BBB", FirstTop + ParagraphPitch)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var gap = Invoke(start, PointerInterface, CreatePointerMethod, Gap, LogicalDirection.Forward)!;
        var endOfFirst = Invoke(start, PointerInterface, CreatePointerMethod, TextEnd, LogicalDirection.Forward)!;
        var startOfSecond = Invoke(start, PointerInterface, CreatePointerMethod, SecondParagraphText, LogicalDirection.Forward)!;

        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(TwoParagraphSymbols);
        await Assert.That(InsertionOffsets(container)).IsEqualTo("3,4,5,6,10,11,12,13");
        await Assert.That(OffsetOf(start, Invoke(gap, PointerInterface, GetInsertionMethod, LogicalDirection.Forward)!)).IsEqualTo(SecondParagraphText);
        await Assert.That(OffsetOf(start, Invoke(gap, PointerInterface, GetInsertionMethod, LogicalDirection.Backward)!)).IsEqualTo(TextEnd);
        await Assert.That(OffsetOf(start, Invoke(endOfFirst, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)!)).IsEqualTo(SecondParagraphText);
        await Assert.That(OffsetOf(start, Invoke(startOfSecond, PointerInterface, GetNextInsertionMethod, LogicalDirection.Backward)!)).IsEqualTo(TextEnd);
        await Assert.That(OffsetOf(start, NextInsertion(start, SecondParagraphMiddle, LogicalDirection.Forward)!)).IsEqualTo(SecondParagraphMiddle + 1);
        await Assert.That(NextInsertion(start, SecondParagraphEnd, LogicalDirection.Forward)).IsNull();
    }

    /// <summary>The inner edges of a hyperlink are no insertion positions; a position there leaves the link, and positions before and after the link are.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheInnerEdgesOfAHyperlinkAreNoInsertionPositions()
    {
        var label = Label("AAA", FirstTop);
        FixedPage.SetNavigateUri(label, new("http://example.com/target"));
        var container = Container(Host([label]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inner = Invoke(start, PointerInterface, CreatePointerMethod, LinkTextStart, LogicalDirection.Forward)!;
        var innerEnd = Invoke(start, PointerInterface, CreatePointerMethod, LinkTextEnd, LogicalDirection.Forward)!;

        await Assert.That(InsertionOffsets(container)).IsEqualTo($"{BeforeObject},{LinkTextStart + 1},{LinkTextEnd - 1},{AfterLink}");
        await Assert.That((bool)Invoke(inner, PointerInterface, MoveToInsertionMethod, LogicalDirection.Forward)!).IsTrue();
        await Assert.That(OffsetOf(start, inner)).IsEqualTo(BeforeObject);
        await Assert.That((bool)Invoke(innerEnd, PointerInterface, MoveToInsertionMethod, LogicalDirection.Forward)!).IsTrue();
        await Assert.That(OffsetOf(start, innerEnd)).IsEqualTo(AfterLink);
    }

    /// <summary>An embedded object in an inline container is a caret unit of its own: the positions before and after the container are insertion positions and those inside it are not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PositionsAroundAnImageAreInsertionPositions()
    {
        var container = Container(Host([TestImage()]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var before = Invoke(start, PointerInterface, CreatePointerMethod, BeforeObject, LogicalDirection.Forward)!;
        var after = Invoke(start, PointerInterface, CreatePointerMethod, AfterImage, LogicalDirection.Forward)!;

        await Assert.That(InsertionOffsets(container)).IsEqualTo($"{BeforeObject},{AfterImage}");
        await Assert.That(OffsetOf(start, Invoke(before, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)!)).IsEqualTo(AfterImage);
        await Assert.That(OffsetOf(start, Invoke(after, PointerInterface, GetNextInsertionMethod, LogicalDirection.Backward)!)).IsEqualTo(BeforeObject);
        await Assert.That(Invoke(after, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)).IsNull();
    }

    /// <summary>A glyph run without caret stops accepts every position of its text, as in WPF, so the middle of a surrogate pair is an insertion position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APositionInsideASurrogatePairFollowsTheCaretStopsOfTheGlyphRun()
    {
        var container = Container(Document("A\uD83D\uDE00B"));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var beforePair = Invoke(start, PointerInterface, CreatePointerMethod, TextStart + 1, LogicalDirection.Forward)!;
        var insidePair = Invoke(start, PointerInterface, CreatePointerMethod, InsidePair, LogicalDirection.Forward)!;

        await Assert.That((bool)Prop(beforePair, PointerInterface, IsAtInsertionProperty)!).IsTrue();
        await Assert.That((bool)Prop(insidePair, PointerInterface, IsAtInsertionProperty)!).IsTrue();
        await Assert.That(InsertionOffsets(container)).IsEqualTo($"{TextStart},{TextStart + 1},{InsidePair},{AfterPair},{AfterLastCharacter}");
        await Assert.That(OffsetOf(start, Invoke(beforePair, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)!)).IsEqualTo(InsidePair);
    }

    /// <summary>A document without content has no insertion position, and moving to one leaves the position where it is.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AContainerWithoutContentHasNoInsertionPosition()
    {
        var container = Activator.CreateInstance(FrameworkType("NullTextContainer"), true)!;
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var moving = Invoke(start, PointerInterface, CreatePointerMethod)!;

        await Assert.That((bool)Prop(start, PointerInterface, IsAtInsertionProperty)!).IsFalse();
        await Assert.That((bool)Invoke(moving, PointerInterface, MoveToInsertionMethod, LogicalDirection.Forward)!).IsFalse();
        await Assert.That((bool)Invoke(moving, PointerInterface, MoveToNextInsertionMethod, LogicalDirection.Backward)!).IsFalse();
        await Assert.That(Invoke(start, PointerInterface, GetNextInsertionMethod, LogicalDirection.Forward)).IsNull();
    }

    /// <summary>In a document sequence the insertion positions of the documents are the insertion positions of the sequence, and the next one crosses from one document into the next.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InASequenceTheNextInsertionPositionCrossesTheDocuments()
    {
        var sequence = new FixedDocumentSequence();
        AddDocument(sequence, Document("AB"));
        AddDocument(sequence, Document("CD"));
        var container = ((IServiceProvider)sequence).GetService(FrameworkType(ContainerInterface))!;
        var pointer = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod)!;
        var text = new StringBuilder();

        await Assert.That((bool)Invoke(pointer, PointerInterface, MoveToInsertionMethod, LogicalDirection.Forward)!).IsTrue();
        do
        {
            if ((TextPointerContext)Invoke(pointer, PointerInterface, ContextMethod, LogicalDirection.Forward)! == TextPointerContext.Text)
            {
                var buffer = new char[1];
                _ = Invoke(pointer, PointerInterface, GetTextMethod, LogicalDirection.Forward, buffer, 0, 1);
                _ = text.Append(buffer[0]);
            }
        }
        while ((bool)Invoke(pointer, PointerInterface, MoveToNextInsertionMethod, LogicalDirection.Forward)!);

        await Assert.That(text.ToString()).IsEqualTo("ABCD");
        await Assert.That((bool)Prop(pointer, PointerInterface, IsAtInsertionProperty)!).IsTrue();
    }

    /// <summary>Lists the offsets of the insertion positions of a container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The offsets separated by commas.</returns>
    private static string InsertionOffsets(object container)
    {
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var count = (int)Prop(container, ContainerInterface, SymbolCountProperty)!;
        var text = new StringBuilder();
        for (var offset = 0; offset <= count; offset++)
        {
            var position = Invoke(start, PointerInterface, CreatePointerMethod, offset, LogicalDirection.Forward)!;
            if ((bool)Prop(position, PointerInterface, IsAtInsertionProperty)!)
            {
                _ = text.Append(text.Length > 0 ? "," : string.Empty).Append(offset);
            }
        }

        return text.ToString();
    }

    /// <summary>Gets the next insertion position of the position at an offset.</summary>
    /// <param name="start">The start of the container.</param>
    /// <param name="offset">The offset of the position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The frozen position; null when there is none.</returns>
    private static object? NextInsertion(object start, int offset, LogicalDirection direction) =>
        Invoke(Invoke(start, PointerInterface, CreatePointerMethod, offset, LogicalDirection.Forward)!, PointerInterface, GetNextInsertionMethod, direction);

    /// <summary>Gets the distance from the start of the container to a position.</summary>
    /// <param name="start">The start of the container.</param>
    /// <param name="position">The position.</param>
    /// <returns>The offset.</returns>
    private static int OffsetOf(object start, object position) => (int)Invoke(start, PointerInterface, OffsetMethod, position)!;

    /// <summary>Calls a method of an internal interface of the text object model.</summary>
    /// <param name="target">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object target, string type, string method, params object?[] arguments) => FindMethod(type, method, arguments).Invoke(target, arguments);

    /// <summary>Finds the method of an interface that has a name and takes the given arguments.</summary>
    /// <param name="type">The name of the interface.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The method.</returns>
    private static MethodInfo FindMethod(string type, string method, object?[] arguments)
    {
        foreach (var candidate in FrameworkType(type).GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (candidate.Name == method && AcceptsArguments(candidate, arguments))
            {
                return candidate;
            }
        }

        throw new MissingMethodException(type, method);
    }

    /// <summary>Tells whether a method takes arguments of the types of the given ones.</summary>
    /// <param name="candidate">The method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>True when it does.</returns>
    private static bool AcceptsArguments(MethodInfo candidate, object?[] arguments)
    {
        var parameters = candidate.GetParameters();
        if (parameters.Length != arguments.Length)
        {
            return false;
        }

        for (var index = 0; index < parameters.Length; index++)
        {
            if (arguments[index] is { } value && !parameters[index].ParameterType.IsInstanceOfType(value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets a property of an internal interface of the text object model.</summary>
    /// <param name="target">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Prop(object target, string type, string name) => FrameworkType(type).GetProperty(name)!.GetValue(target);

    /// <summary>Finds the type of the exception that a call of a position throws.</summary>
    /// <param name="target">The position.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The type of the exception; null when the call did not throw.</returns>
    private static Type? ThrownBy(object target, string method, params object?[] arguments)
    {
        try
        {
            _ = FindMethod(PointerInterface, method, arguments).Invoke(target, arguments);
            return null;
        }
        catch (TargetInvocationException exception)
        {
            return exception.InnerException?.GetType();
        }
    }

    /// <summary>Gets the text container of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) => Container(viewer.Document!);

    /// <summary>Gets the text container of a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The container.</returns>
    private static object Container(IDocumentPaginatorSource document) => ((IServiceProvider)document).GetService(FrameworkType("FixedTextContainer"))!;

    /// <summary>Finds an internal type of the text object model in the framework assembly.</summary>
    /// <param name="name">The name without the namespace.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(DocumentsNamespace + name, true)!;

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

    /// <summary>Creates an image element of a test page.</summary>
    /// <returns>The element.</returns>
    private static Image TestImage()
    {
        var source = BitmapSource.Create(BitmapEdge, BitmapEdge, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[BitmapBytes], BitmapStride);
        var image = new Image { Width = ImageSize, Height = ImageSize, Source = source };
        FixedPage.SetLeft(image, Left);
        FixedPage.SetTop(image, ImageTop);
        return image;
    }

    /// <summary>Creates a document of one page with a line of text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The document.</returns>
    private static FixedDocument Document(string text)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(Label(text, FirstTop));
        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        return document;
    }

    /// <summary>Adds a document to a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="document">The document.</param>
    private static void AddDocument(FixedDocumentSequence sequence, FixedDocument document)
    {
        DocumentReference reference = new();
        reference.SetDocument(document);
        sequence.References.Add(reference);
    }

    /// <summary>Hosts a viewer of a one page document and lays it out.</summary>
    /// <param name="elements">The elements of the page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(UIElement[] elements)
    {
        var document = new FixedDocument();
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var element in elements)
        {
            _ = page.Children.Add(element);
        }

        _ = document.Pages.Add(new PageContent { Child = page });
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

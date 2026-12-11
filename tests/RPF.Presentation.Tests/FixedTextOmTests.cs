// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Reflection;
using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the text object model that a fixed text container has over its flow order: the positions that walk the scopes and text of the pages as
/// <c>FixedTextPointer</c> of WPF does, the element tree, and the text views of the pages and of the whole container.
/// </summary>
[NotInParallel]
public sealed class FixedTextOmTests
{
    /// <summary>The namespace of the internal text object model types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the interface of the positions.</summary>
    private const string PointerInterface = "ITextPointer";

    /// <summary>The name of the interface of the containers.</summary>
    private const string ContainerInterface = "ITextContainer";

    /// <summary>The name of the interface of the views.</summary>
    private const string ViewInterface = "ITextView";

    /// <summary>The name of the method that creates a position.</summary>
    private const string CreatePointerMethod = "CreatePointer";

    /// <summary>The name of the method that moves a position to the next context.</summary>
    private const string MoveNextMethod = "MoveToNextContextPosition";

    /// <summary>The name of the method that tells what is next to a position.</summary>
    private const string ContextMethod = "GetPointerContext";

    /// <summary>The name of the method that gives the element next to a position.</summary>
    private const string AdjacentMethod = "GetAdjacentElement";

    /// <summary>The name of the method that gives the type of the element next to a position.</summary>
    private const string ElementTypeMethod = "GetElementType";

    /// <summary>The name of the method that gives the distance to another position.</summary>
    private const string OffsetMethod = "GetOffsetToPosition";

    /// <summary>The name of the property that gives the number of symbols of a container.</summary>
    private const string SymbolCountProperty = "SymbolCount";

    /// <summary>The name of the method that compares two positions.</summary>
    private const string CompareToMethod = "CompareTo";

    /// <summary>The name of the method that gives the length of the text run next to a position.</summary>
    private const string TextRunLengthMethod = "GetTextRunLength";

    /// <summary>The name of the method that gives the position at a point.</summary>
    private const string PointToPositionMethod = "GetTextPositionFromPoint";

    /// <summary>The name of the method that tells whether a view shows a position.</summary>
    private const string ContainsMethod = "Contains";

    /// <summary>The name of the method that finds the line of a page that is nearest to a point.</summary>
    private const string SnapToLineMethod = "FindSnapToLine";

    /// <summary>A count of two characters or symbols.</summary>
    private const int TwoCharacters = 2;

    /// <summary>The number of pages of the two page test document.</summary>
    private const int PageCount = 2;

    /// <summary>The index of the output argument of the method that finds a position in the fixed layout.</summary>
    private const int FixedPositionIndex = 2;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>The name of the property that gives the flow nodes of the page.</summary>
    private const string FixedTextBuilderProperty = "FixedTextBuilder";

    /// <summary>The name of the property that gives the first position of a container.</summary>
    private const string StartProperty = "Start";

    /// <summary>The name of the method that gives the text view of a page.</summary>
    private const string GetTextViewMethod = "GetTextView";

    /// <summary>The number of symbols of the one paragraph test page: three starts, three characters and three ends.</summary>
    private const int OneParagraphSymbols = 9;

    /// <summary>The number of symbols before the first character of a one paragraph page: the starts of the section, the paragraph and the run.</summary>
    private const int SymbolsBeforeText = 3;

    /// <summary>The number of pixels along an edge of the test bitmap.</summary>
    private const int BitmapEdge = 2;

    /// <summary>The resolution of the test bitmap in dots per inch.</summary>
    private const double Dpi = 96;

    /// <summary>The number of bytes in the pixels of the test bitmap.</summary>
    private const int BitmapBytes = 16;

    /// <summary>The number of bytes in a row of the test bitmap.</summary>
    private const int BitmapStride = 8;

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

    /// <summary>The distance between the tops of two lines that make one paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The distance between the tops of two lines that do not make one paragraph.</summary>
    private const double ParagraphPitch = 80;

    /// <summary>The top of the first line.</summary>
    private const double FirstTop = 10;

    /// <summary>The top of the image of the test page.</summary>
    private const double ImageTop = 100;

    /// <summary>The size of the image of the test page.</summary>
    private const double ImageSize = 40;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The offset of the first character of the second line of the two line test page.</summary>
    private const int SecondLineText = 9;

    /// <summary>The offset behind the last character of the second line of the two line test page.</summary>
    private const int SecondLineEnd = 12;

    /// <summary>The number of characters of a test label.</summary>
    private const int LabelLength = 3;

    /// <summary>The distance below all text.</summary>
    private const double BelowText = 200;

    /// <summary>The distance to the right of all text.</summary>
    private const double RightOfText = 500;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>The names of the edges of an element.</summary>
    private enum ElementEdgeName
    {
        /// <summary>Before the start symbol.</summary>
        BeforeStart,

        /// <summary>After the start symbol.</summary>
        AfterStart,

        /// <summary>Before the end symbol.</summary>
        BeforeEnd,

        /// <summary>After the end symbol.</summary>
        AfterEnd,
    }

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

    /// <summary>Walking a one paragraph page from the start of the container passes the starts of the section, the paragraph and the run, the text, and their ends.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WalkingAPageVisitsTheScopesAndTheTextInOrder()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));

        await Assert.That(Walk(container)).IsEqualTo("ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,None");
        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(OneParagraphSymbols);
    }

    /// <summary>The start and end of the container are the first and last symbols, and a distance counts a symbol for each start, end and embedded object and a character for each character.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OffsetsCountSymbolsFromTheStartOfTheContainer()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Prop(container, ContainerInterface, "End")!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;

        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, end)!).IsEqualTo(OneParagraphSymbols);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, inside)!).IsEqualTo(SymbolsBeforeText + 1);
        await Assert.That((int)Invoke(inside, PointerInterface, CompareToMethod, start)!).IsGreaterThan(0);
        await Assert.That((int)Invoke(start, PointerInterface, CompareToMethod, start)!).IsEqualTo(0);
        await Assert.That((int)Invoke(Invoke(start, PointerInterface, CreatePointerMethod)!, PointerInterface, CompareToMethod, start)!).IsEqualTo(0);
    }

    /// <summary>The elements of the scopes are a section, a paragraph and a run; text and the container edge have no element type.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementTypesNameTheScopes()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var pointer = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod)!;

        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsEqualTo(typeof(Section));
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Backward)).IsNull();
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsEqualTo(typeof(Paragraph));
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsEqualTo(typeof(Run));
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Backward)).IsEqualTo(typeof(Paragraph));
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsNull();
        await Assert.That(Invoke(pointer, PointerInterface, ContextMethod, LogicalDirection.Forward)!.ToString()).IsEqualTo("Text");
    }

    /// <summary>The element next to the start of a paragraph is a paragraph object with the text of the paragraph; the elements of sections and runs have no object.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheElementNextToAParagraphIsAParagraphThatHoldsItsText()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var pointer = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod)!;

        await Assert.That(Invoke(pointer, PointerInterface, AdjacentMethod, LogicalDirection.Forward)).IsNull();
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        var paragraph = (Paragraph)Invoke(pointer, PointerInterface, AdjacentMethod, LogicalDirection.Forward)!;

        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(((Run)paragraph.Inlines.FirstInline!).Text).IsEqualTo("AAA");
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        await Assert.That(Invoke(pointer, PointerInterface, AdjacentMethod, LogicalDirection.Forward)).IsNull();
    }

    /// <summary>Text can be read from a position in pieces of at most the size that was asked, and the length of the run is what is left of the node.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextIsReadFromAPositionInTheRun()
    {
        var container = Container(Host([Label("ABC", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var buffer = new char[TwoCharacters];
        object?[] arguments = [LogicalDirection.Forward, buffer, 0, buffer.Length];

        await Assert.That((int)Invoke(inside, PointerInterface, TextRunLengthMethod, LogicalDirection.Forward)!).IsEqualTo(LabelLength - 1);
        await Assert.That((string)Invoke(inside, PointerInterface, "GetTextInRun", LogicalDirection.Forward)!).IsEqualTo("BC");
        await Assert.That((int)InvokeRaw(inside, PointerInterface, "GetTextInRun", arguments)!).IsEqualTo(TwoCharacters);
        await Assert.That(new string(buffer)).IsEqualTo("BC");
        await Assert.That((int)Invoke(inside, PointerInterface, TextRunLengthMethod, LogicalDirection.Backward)!).IsEqualTo(1);
    }

    /// <summary>A distance outside the content is refused, a frozen position cannot move, and positions in one run share a scope that the start of the container does not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PositionsRefuseMovesOutsideTheContentAndFrozenPositionsDoNotMove()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var first = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var second = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + TwoCharacters, LogicalDirection.Forward)!;
        var frozen = Invoke(first, PointerInterface, "GetFrozenPointer", LogicalDirection.Forward)!;

        await Assert.That(ThrownBy(start, "CreatePointer", OneParagraphSymbols + 1, LogicalDirection.Forward)).IsEqualTo(typeof(ArgumentException));
        await Assert.That(ThrownBy(Invoke(start, PointerInterface, CreatePointerMethod)!, "MoveByOffset", -1)).IsEqualTo(typeof(ArgumentException));
        await Assert.That(ThrownBy(frozen, MoveNextMethod, LogicalDirection.Forward)).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That((bool)Prop(frozen, PointerInterface, "IsFrozen")!).IsTrue();
        await Assert.That((bool)Invoke(first, PointerInterface, "HasEqualScope", second)!).IsTrue();
        await Assert.That((bool)Invoke(first, PointerInterface, "HasEqualScope", start)!).IsFalse();
        await Assert.That(ThrownBy(first, "InsertTextInRun", "x")).IsEqualTo(typeof(InvalidOperationException));
    }

    /// <summary>Moving to an element edge puts the position before or after the start or the end symbol of the element that holds it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingToAnElementEdgeFindsTheSymbolsAroundTheScope()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var edges = new Dictionary<ElementEdgeName, int>();
        foreach (var edge in Enum.GetValues<ElementEdgeName>())
        {
            var pointer = Invoke(inside, PointerInterface, CreatePointerMethod)!;
            _ = Invoke(pointer, PointerInterface, "MoveToElementEdge", Enum.Parse(FrameworkType("ElementEdge"), edge.ToString()));
            edges[edge] = (int)Invoke(start, PointerInterface, OffsetMethod, pointer)!;
        }

        await Assert.That(edges[ElementEdgeName.BeforeStart]).IsEqualTo(SymbolsBeforeText - 1);
        await Assert.That(edges[ElementEdgeName.AfterStart]).IsEqualTo(SymbolsBeforeText);
        await Assert.That(edges[ElementEdgeName.BeforeEnd]).IsEqualTo(SymbolsBeforeText + LabelLength);
        await Assert.That(edges[ElementEdgeName.AfterEnd]).IsEqualTo(SymbolsBeforeText + LabelLength + 1);
    }

    /// <summary>Text with a destination is in a hyperlink scope between the paragraph and the run, and the element next to its start is a hyperlink to the destination.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextWithADestinationIsInAHyperlinkScope()
    {
        var destination = new Uri("http://example.com/target");
        var label = Label("AAA", FirstTop);
        FixedPage.SetNavigateUri(label, destination);
        var container = Container(Host([label]));
        var pointer = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod)!;
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);

        await Assert.That(Walk(container)).IsEqualTo("ElementStart,ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,ElementEnd,None");
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsEqualTo(typeof(Hyperlink));
        var link = (Hyperlink)Invoke(pointer, PointerInterface, AdjacentMethod, LogicalDirection.Forward)!;
        await Assert.That(link.NavigateUri).IsEqualTo(destination);
    }

    /// <summary>An image is an embedded object in an inline container in its paragraph.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnImageIsAnEmbeddedObjectInAnInlineContainer()
    {
        var container = Container(Host([TestImage()]));
        var pointer = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod)!;
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);

        await Assert.That(Walk(container)).IsEqualTo("ElementStart,ElementStart,ElementStart,EmbeddedElement,ElementEnd,ElementEnd,ElementEnd,None");
        await Assert.That(Invoke(pointer, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsEqualTo(typeof(InlineUIContainer));
        _ = Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward);
        await Assert.That(Invoke(pointer, PointerInterface, ContextMethod, LogicalDirection.Forward)!.ToString()).IsEqualTo("EmbeddedElement");
        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(SymbolsBeforeText + 1 + SymbolsBeforeText);
    }

    /// <summary>A walk across pages reads the pages that were not read, in their place, and counts the symbols of all of them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WalkingAcrossPagesReadsThemOnDemand()
    {
        var container = Container(HostPages([Label("AAA", FirstTop)], [Label("BBB", FirstTop)]));
        _ = Prop(container, ContainerInterface, StartProperty);

        await Assert.That(Describe(container)).IsEqualTo("Boundary,Virtual:0,Virtual:1,Boundary");
        await Assert.That(Walk(container)).IsEqualTo(
            "ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,None");
        await Assert.That(Describe(container)).DoesNotContain("Virtual");
        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(PageCount * OneParagraphSymbols);
    }

    /// <summary>The view of a page shows the whole page as one segment, contains the positions of the page, and says where text is hit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewOfAPageShowsItsTextAndFindsPositionsAtPoints()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var view = Call(container, GetTextViewMethod, 0)!;
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var segments = (IList)Prop(view, ViewInterface, "TextSegments")!;
        var hitStart = Invoke(view, ViewInterface, PointToPositionMethod, new Point(Left + Half, FirstTop + (Em * Half)), false);
        var hitNothing = Invoke(view, ViewInterface, PointToPositionMethod, new Point(Left + RightOfText, FirstTop + BelowText), false);
        var snapped = Invoke(view, ViewInterface, PointToPositionMethod, new Point(Left + RightOfText, FirstTop + BelowText), true);

        await Assert.That(segments.Count).IsEqualTo(1);
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, inside)!).IsTrue();
        await Assert.That((bool)Prop(view, ViewInterface, "IsValid")!).IsTrue();
        await Assert.That(hitStart).IsNotNull();
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, hitStart!)!).IsEqualTo(SymbolsBeforeText);
        await Assert.That(hitNothing).IsNull();
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, snapped!)!).IsEqualTo(SymbolsBeforeText + LabelLength);
    }

    /// <summary>The caret units of a text run are its characters, and the line range of a position is the text of the line of the position.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CaretUnitsAndLineRangesFollowTheText()
    {
        var container = Container(Host([Label("AAA", FirstTop), Label("BBB", FirstTop + LinePitch)]));
        var view = Call(container, GetTextViewMethod, 0)!;
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var next = Invoke(view, ViewInterface, "GetNextCaretUnitPosition", inside, LogicalDirection.Forward)!;
        var range = Invoke(view, ViewInterface, "GetLineRange", inside)!;
        var rangeStart = range.GetType().GetProperty("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(range)!;
        var rangeEnd = range.GetType().GetProperty("End", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(range)!;

        await Assert.That((bool)Invoke(view, ViewInterface, "IsAtCaretUnitBoundary", inside)!).IsTrue();
        await Assert.That((int)Invoke(inside, PointerInterface, OffsetMethod, next)!).IsEqualTo(1);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, rangeStart)!).IsEqualTo(SymbolsBeforeText);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, rangeEnd)!).IsEqualTo(SymbolsBeforeText + LabelLength);
    }

    /// <summary>Moving by a line goes to the next line of the page, and stays where it is at the last line.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingByLinesGoesToTheNeighbourLine()
    {
        var container = Container(Host([Label("AAA", FirstTop), Label("BBB", FirstTop + LinePitch)]));
        var view = Call(container, GetTextViewMethod, 0)!;
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        object?[] down = [inside, double.NaN, 1, 0.0, 0];
        object?[] up = [inside, double.NaN, -1, 0.0, 0];

        var moved = InvokeRaw(view, ViewInterface, "GetPositionAtNextLine", down)!;
        var offset = (int)Invoke(start, PointerInterface, OffsetMethod, moved)!;
        _ = InvokeRaw(view, ViewInterface, "GetPositionAtNextLine", up);

        await Assert.That((int)down[4]!).IsEqualTo(1);
        await Assert.That(offset).IsGreaterThanOrEqualTo(SecondLineText);
        await Assert.That(offset).IsLessThanOrEqualTo(SecondLineEnd);
        await Assert.That((int)up[4]!).IsEqualTo(0);
    }

    /// <summary>A point is snapped to the line whose box is nearest to it, and a point in a box finds that line.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APointSnapsToTheNearestLine()
    {
        var container = Container(Host([Label("AAA", FirstTop), Label("BBB", FirstTop + LinePitch), Label("CCC", FirstTop + ParagraphPitch)]));
        var structure = Call(container, "GetStructure", 0)!;
        var first = Get(structure, "FirstLine");
        var last = Get(structure, "LastLine");

        await Assert.That(Call(structure, SnapToLineMethod, new Point(Left + 1, 0))).IsSameReferenceAs(first);
        await Assert.That(Call(structure, SnapToLineMethod, new Point(Left + 1, FirstTop + ParagraphPitch + BelowText))).IsSameReferenceAs(last);
        await Assert.That(Call(structure, SnapToLineMethod, new Point(Left + 1, FirstTop + ParagraphPitch + (Em * Half)))).IsSameReferenceAs(last);
        await Assert.That(Call(structure, SnapToLineMethod, new Point(Left + 1, FirstTop + (Em * Half)))).IsSameReferenceAs(first);
    }

    /// <summary>A position in the fixed layout maps to the flow order and back to the same character.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FixedPositionsMapToFlowPositionsAndBack()
    {
        var container = Container(Host([Label("AAA", FirstTop), Label("BBB", FirstTop + ParagraphPitch)]));
        var builder = Get(container, FixedTextBuilderProperty)!;
        var runs = (IList)Call(container, "GetRuns", 0)!;
        var node = Get(runs[1]!, "Node")!;
        var fixedPosition = Activator.CreateInstance(FrameworkType("FixedPosition"), node, TwoCharacters)!;

        var flow = Call(builder, "CreateFlowPosition", fixedPosition)!;
        object?[] arguments = [flow, LogicalDirection.Forward, null];
        var found = (bool)FindMethod(FrameworkType("FixedTextBuilder"), "GetFixedPosition", arguments.Length, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Invoke(null, arguments)!;

        await Assert.That(found).IsTrue();
        await Assert.That(Get(arguments[FixedPositionIndex]!, "Offset")).IsEqualTo(TwoCharacters);
        await Assert.That(Get(arguments[FixedPositionIndex]!, "Node")).IsEqualTo(node);
    }

    /// <summary>The view of the whole container shows one segment for each page, contains the positions of every page and has no point to look at.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewOfTheContainerCoversAllPages()
    {
        var container = Container(HostPages([Label("AAA", FirstTop)], [Label("BBB", FirstTop)]));
        var view = Prop(container, ContainerInterface, "TextView")!;
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Prop(container, ContainerInterface, "End")!;

        await Assert.That(((IList)Prop(view, ViewInterface, "TextSegments")!).Count).IsEqualTo(PageCount);
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, start)!).IsTrue();
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, end)!).IsTrue();
        await Assert.That(ThrownBy(view, PointToPositionMethod, new Point(1, 1), true, ViewInterface)).IsEqualTo(typeof(NotSupportedException));
    }

    /// <summary>Describes the flow nodes of a container as their kinds.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The kinds separated by commas, with the page of virtual nodes.</returns>
    private static string Describe(object container)
    {
        var map = Get(Get(container, FixedTextBuilderProperty)!, "FixedFlowMap")!;
        var indexer = map.GetType().GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var count = (int)Get(map, "FlowCount")!;
        var text = new StringBuilder();
        for (var fp = 0; fp < count; fp++)
        {
            var node = indexer.GetValue(map, [fp])!;
            var type = Get(node, nameof(Type))!.ToString()!;
            _ = text.Append(fp > 0 ? "," : string.Empty).Append(type);
            if (type == "Virtual")
            {
                _ = text.Append(':').Append((int)Get(node, "Value")!);
            }
        }

        return text.ToString();
    }

    /// <summary>Walks the container context by context from its start.</summary>
    /// <param name="container">The container.</param>
    /// <returns>What is next to the position at each step, with the length of text, ending with <c>None</c>.</returns>
    private static string Walk(object container)
    {
        var pointer = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod)!;
        var text = new StringBuilder();
        while (true)
        {
            var context = (TextPointerContext)Invoke(pointer, PointerInterface, ContextMethod, LogicalDirection.Forward)!;
            _ = text.Append(text.Length > 0 ? "," : string.Empty).Append(context);
            if (context == TextPointerContext.Text)
            {
                _ = text.Append(':').Append((int)Invoke(pointer, PointerInterface, TextRunLengthMethod, LogicalDirection.Forward)!);
            }

            if (!(bool)Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Forward)!)
            {
                return text.ToString();
            }
        }
    }

    /// <summary>Calls a method of an internal interface of the text object model.</summary>
    /// <param name="target">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object target, string type, string method, params object?[] arguments) => InvokeRaw(target, type, method, arguments);

    /// <summary>Calls a method of an internal interface, so that the caller sees the values of the arguments that the method wrote.</summary>
    /// <param name="target">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments; they receive the values of the output arguments.</param>
    /// <returns>The result.</returns>
    private static object? InvokeRaw(object target, string type, string method, object?[] arguments) =>
        FindMethod(FrameworkType(type), method, arguments.Length, BindingFlags.Instance | BindingFlags.Public).Invoke(target, arguments);

    /// <summary>Finds the method of a type that has a name and a number of parameters.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameterCount">The number of parameters.</param>
    /// <param name="flags">Which methods to look at.</param>
    /// <returns>The method.</returns>
    private static MethodInfo FindMethod(Type type, string name, int parameterCount, BindingFlags flags)
    {
        foreach (var method in type.GetMethods(flags))
        {
            if (method.Name == name && method.GetParameters().Length == parameterCount)
            {
                return method;
            }
        }

        throw new MissingMethodException(type.FullName, name);
    }

    /// <summary>Gets a property of an internal interface of the text object model.</summary>
    /// <param name="target">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Prop(object target, string type, string name) => FrameworkType(type).GetProperty(name)!.GetValue(target);

    /// <summary>Finds the type of the exception that a call throws.</summary>
    /// <param name="target">The object.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments; a final text argument that names an interface selects it, otherwise the position interface is used.</param>
    /// <returns>The type of the exception; null when the call did not throw.</returns>
    private static Type? ThrownBy(object target, string method, params object?[] arguments)
    {
        var type = PointerInterface;
        if (arguments is [.., string name] && name == ViewInterface)
        {
            type = name;
            arguments = arguments[..^1];
        }

        try
        {
            _ = InvokeRaw(target, type, method, arguments);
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
    private static object Container(DocumentViewer viewer) => ((IServiceProvider)viewer.Document!).GetService(FrameworkType("FixedTextContainer"))!;

    /// <summary>Gets a non-public instance property.</summary>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Get(object target, string name) => target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(target);

    /// <summary>Calls a non-public instance method.</summary>
    /// <param name="target">The object.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Call(object target, string method, params object?[] arguments) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, arguments);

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

    /// <summary>Hosts a viewer of a one page document and lays it out.</summary>
    /// <param name="elements">The elements of the page in markup order.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(UIElement[] elements) => HostPages(elements);

    /// <summary>Hosts a viewer of a document of pages and lays it out.</summary>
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

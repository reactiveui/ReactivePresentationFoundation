// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections;
using System.Reflection;
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the text object model that a document sequence has over the text containers of its documents: positions that walk across the documents as
/// <c>DocumentSequenceTextPointer</c> of WPF does, the list of the documents, and the text views of the pages of the sequence.
/// </summary>
[NotInParallel]
public sealed class DocumentSequenceTextOmTests
{
    /// <summary>The namespace of the internal text object model types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the property that gives the text container of a view or a position.</summary>
    private const string TextContainerProperty = "TextContainer";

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

    /// <summary>The name of the method that gives the distance to another position.</summary>
    private const string OffsetMethod = "GetOffsetToPosition";

    /// <summary>The name of the method that compares two positions.</summary>
    private const string CompareToMethod = "CompareTo";

    /// <summary>The name of the method that gives the type of the element next to a position.</summary>
    private const string ElementTypeMethod = "GetElementType";

    /// <summary>The name of the property that gives the number of symbols of a container.</summary>
    private const string SymbolCountProperty = "SymbolCount";

    /// <summary>The name of the property that gives the first position of a container.</summary>
    private const string StartProperty = "Start";

    /// <summary>The name of the property that gives the last position of a container.</summary>
    private const string EndProperty = "End";

    /// <summary>The name of the method that gives the next position that has another context.</summary>
    private const string GetNextMethod = "GetNextContextPosition";

    /// <summary>The name of the method that copies the text of the run next to a position.</summary>
    private const string GetTextInRunMethod = "GetTextInRun";

    /// <summary>The name of the method that tells whether two positions are in the same scope.</summary>
    private const string EqualScopeMethod = "HasEqualScope";

    /// <summary>The name of the property that tells whether a position is frozen.</summary>
    private const string FrozenProperty = "IsFrozen";

    /// <summary>The name of the method that moves a position by a number of symbols.</summary>
    private const string MoveByOffsetMethod = "MoveByOffset";

    /// <summary>The text of the context that has nothing next to a position.</summary>
    private const string NoneContext = "None";

    /// <summary>The name of the property that gives the distance of a position from the start.</summary>
    private const string OffsetProperty = "Offset";

    /// <summary>The name of the method that tells whether a view shows a position.</summary>
    private const string ContainsMethod = "Contains";

    /// <summary>The name of the property that gives the ranges of a view.</summary>
    private const string TextSegmentsProperty = "TextSegments";

    /// <summary>The name of the method that gives the position in a document for a position of the sequence.</summary>
    private const string MapChildMethod = "MapChildPositionToParent";

    /// <summary>The number of symbols of the one paragraph test page: three starts, three characters and three ends.</summary>
    private const int OneParagraphSymbols = 9;

    /// <summary>The number of symbols before the first character of a one paragraph page: the starts of the section, the paragraph and the run.</summary>
    private const int SymbolsBeforeText = 3;

    /// <summary>The number of characters of a test label.</summary>
    private const int LabelLength = 3;

    /// <summary>The number of documents of the test sequence.</summary>
    private const int DocumentCount = 2;

    /// <summary>The number of symbols that a test moves a position by.</summary>
    private const int StepCount = 2;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 300;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstTop = 10;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>The walk over two documents of one paragraph each.</summary>
    private const string TwoParagraphWalk =
        "ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,None";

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

    /// <summary>A sequence answers the text container of its documents as a service.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheSequenceAnswersATextContainerThatIsNotTheContainerOfAnyDocument()
    {
        var first = Document([Label("AAA", FirstTop)]);
        var sequence = Sequence(first, Document([Label("BBB", FirstTop)]));

        var container = ((IServiceProvider)sequence).GetService(FrameworkType(ContainerInterface));

        await Assert.That(container).IsNotNull();
        await Assert.That(container!.GetType().Name).IsEqualTo("DocumentSequenceTextContainer");
        await Assert.That(((IServiceProvider)first).GetService(FrameworkType(ContainerInterface))).IsNotNull();
        await Assert.That(((IServiceProvider)first).GetService(FrameworkType(ContainerInterface))).IsNotEqualTo(container);
        await Assert.That(((IServiceProvider)sequence).GetService(FrameworkType(ContainerInterface))).IsSameReferenceAs(container);
    }

    /// <summary>Walking from the start of the container passes the scopes of all documents in order without a symbol between two documents.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WalkingTheSequenceVisitsTheScopesOfEveryDocumentInOrder()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));

        await Assert.That(Walk(container)).IsEqualTo(TwoParagraphWalk);
        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(DocumentCount * OneParagraphSymbols);
    }

    /// <summary>Distances and comparisons count across documents, and the end of a document is the start of the next one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheEndOfADocumentAndTheStartOfTheNextAreOnePlace()
    {
        var sequence = Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)]));
        var container = Container(sequence);
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var endOfFirst = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols, LogicalDirection.Forward)!;
        var startOfSecond = Call(container, MapChildMethod, ChildContainerStart(sequence, 1))!;
        var inSecond = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols + SymbolsBeforeText + 1, LogicalDirection.Forward)!;

        await Assert.That((int)Invoke(endOfFirst, PointerInterface, CompareToMethod, startOfSecond)!).IsEqualTo(0);
        await Assert.That((int)Invoke(endOfFirst, PointerInterface, OffsetMethod, startOfSecond)!).IsEqualTo(0);
        await Assert.That((int)Invoke(startOfSecond, PointerInterface, OffsetMethod, inSecond)!).IsEqualTo(SymbolsBeforeText + 1);
        await Assert.That((int)Invoke(inSecond, PointerInterface, OffsetMethod, start)!).IsEqualTo(-(OneParagraphSymbols + SymbolsBeforeText + 1));
        await Assert.That((int)Invoke(inSecond, PointerInterface, CompareToMethod, endOfFirst)!).IsGreaterThan(0);
        await Assert.That((int)Invoke(start, PointerInterface, CompareToMethod, inSecond)!).IsLessThan(0);
        await Assert.That((int)Prop(inSecond, PointerInterface, OffsetProperty)!).IsEqualTo(OneParagraphSymbols + SymbolsBeforeText + 1);
    }

    /// <summary>What is next to a position at the end of a document is what is next to the start of the next document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheContextAtTheEndOfADocumentLooksIntoTheNextDocument()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Prop(container, ContainerInterface, EndProperty)!;
        var between = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols, LogicalDirection.Forward)!;

        await Assert.That(Invoke(between, PointerInterface, ContextMethod, LogicalDirection.Forward)!.ToString()).IsEqualTo("ElementStart");
        await Assert.That(Invoke(between, PointerInterface, ContextMethod, LogicalDirection.Backward)!.ToString()).IsEqualTo("ElementEnd");
        await Assert.That(Invoke(between, PointerInterface, ElementTypeMethod, LogicalDirection.Forward)).IsEqualTo(typeof(Section));
        await Assert.That(Invoke(between, PointerInterface, ElementTypeMethod, LogicalDirection.Backward)).IsEqualTo(typeof(Section));
        await Assert.That(Invoke(start, PointerInterface, ContextMethod, LogicalDirection.Backward)!.ToString()).IsEqualTo(NoneContext);
        await Assert.That(Invoke(end, PointerInterface, ContextMethod, LogicalDirection.Forward)!.ToString()).IsEqualTo(NoneContext);
    }

    /// <summary>Text is read from the document that holds the position, and the length of its run stops at the end of the run.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextIsReadFromTheDocumentThatHoldsThePosition()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inSecond = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols + SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var buffer = new char[LabelLength];
        object?[] arguments = [LogicalDirection.Forward, buffer, 0, buffer.Length];

        await Assert.That((string)Invoke(inSecond, PointerInterface, GetTextInRunMethod, LogicalDirection.Forward)!).IsEqualTo("BB");
        await Assert.That((int)Invoke(inSecond, PointerInterface, "GetTextRunLength", LogicalDirection.Forward)!).IsEqualTo(LabelLength - 1);
        await Assert.That((int)InvokeRaw(inSecond, PointerInterface, GetTextInRunMethod, arguments)!).IsEqualTo(LabelLength - 1);
        await Assert.That(new string(buffer, 0, LabelLength - 1)).IsEqualTo("BB");
        await Assert.That(ThrownBy(inSecond, GetTextInRunMethod, LogicalDirection.Forward, buffer, -1, 1)).IsEqualTo(typeof(ArgumentOutOfRangeException));
        await Assert.That(ThrownBy(inSecond, GetTextInRunMethod, LogicalDirection.Forward, buffer, 0, LabelLength + 1)).IsEqualTo(typeof(ArgumentOutOfRangeException));
    }

    /// <summary>A position moves across documents in both directions, a distance past the content throws, and a move by an offset past the content does not move.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PositionsMoveAcrossDocumentsAndRefuseDistancesOutsideTheContent()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Prop(container, ContainerInterface, EndProperty)!;
        var pointer = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols - 1, LogicalDirection.Forward)!;

        var moved = (int)Invoke(pointer, PointerInterface, MoveByOffsetMethod, StepCount)!;
        await Assert.That(moved).IsEqualTo(StepCount);
        await Assert.That((int)Prop(pointer, PointerInterface, OffsetProperty)!).IsEqualTo(OneParagraphSymbols + 1);
        await Assert.That((int)Invoke(pointer, PointerInterface, MoveByOffsetMethod, -(OneParagraphSymbols + 1))!).IsEqualTo(-(OneParagraphSymbols + 1));
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, pointer)!).IsEqualTo(0);
        await Assert.That((int)Invoke(pointer, PointerInterface, MoveByOffsetMethod, -1)!).IsEqualTo(0);
        await Assert.That(ThrownBy(start, CreatePointerMethod, (DocumentCount * OneParagraphSymbols) + 1, LogicalDirection.Forward)).IsEqualTo(typeof(ArgumentException));
        await Assert.That(ThrownBy(end, CreatePointerMethod, -((DocumentCount * OneParagraphSymbols) + 1), LogicalDirection.Forward)).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>Moving to the next context walks over the gap between two documents, backward as well as forward.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MovingContextByContextCrossesTheDocuments()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));
        var end = Prop(container, ContainerInterface, EndProperty)!;
        var pointer = Invoke(end, PointerInterface, CreatePointerMethod)!;
        var steps = 0;
        while ((bool)Invoke(pointer, PointerInterface, MoveNextMethod, LogicalDirection.Backward)!)
        {
            steps++;
        }

        await Assert.That(steps).IsEqualTo(DocumentCount * (OneParagraphSymbols - LabelLength + 1));
        await Assert.That((int)Prop(pointer, PointerInterface, OffsetProperty)!).IsEqualTo(0);
        await Assert.That(Invoke(pointer, PointerInterface, GetNextMethod, LogicalDirection.Backward)).IsNull();
        await Assert.That(Invoke(pointer, PointerInterface, GetNextMethod, LogicalDirection.Forward)).IsNotNull();
    }

    /// <summary>A frozen position cannot move, refuses edits, and gives a frozen position of the other direction on request.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FrozenPositionsDoNotMoveAndTheDocumentIsReadOnly()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var frozen = Invoke(inside, PointerInterface, "GetFrozenPointer", LogicalDirection.Backward)!;
        var foreign = Prop(Container(Sequence(Document([Label("CCC", FirstTop)]))), ContainerInterface, StartProperty)!;

        await Assert.That((bool)Prop(frozen, PointerInterface, FrozenProperty)!).IsTrue();
        await Assert.That((bool)Prop(start, PointerInterface, FrozenProperty)!).IsTrue();
        await Assert.That((bool)Prop(inside, PointerInterface, FrozenProperty)!).IsFalse();
        await Assert.That((LogicalDirection)Prop(frozen, PointerInterface, nameof(LogicalDirection))!).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(Invoke(frozen, PointerInterface, "GetFrozenPointer", LogicalDirection.Backward)).IsSameReferenceAs(frozen);
        await Assert.That(ThrownBy(frozen, MoveNextMethod, LogicalDirection.Forward)).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(ThrownBy(start, MoveByOffsetMethod, 1)).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(ThrownBy(inside, "InsertTextInRun", "x")).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(ThrownBy(inside, "DeleteContentToPosition", start)).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(ThrownBy(inside, "MoveToPosition", foreign)).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>Positions in one scope are equal in scope, and positions at the document level of two documents share a scope.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScopesAreComparedInsideADocumentAndAtTheDocumentLevelAcrossDocuments()
    {
        var sequence = Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)]));
        var container = Container(sequence);
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Prop(container, ContainerInterface, EndProperty)!;
        var inFirst = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var nextInFirst = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + StepCount, LogicalDirection.Forward)!;
        var inSecond = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols + SymbolsBeforeText + 1, LogicalDirection.Forward)!;

        await Assert.That((bool)Invoke(inFirst, PointerInterface, EqualScopeMethod, nextInFirst)!).IsTrue();
        await Assert.That((bool)Invoke(inFirst, PointerInterface, EqualScopeMethod, start)!).IsFalse();
        await Assert.That((bool)Invoke(start, PointerInterface, EqualScopeMethod, end)!).IsTrue();
        await Assert.That(Prop(inFirst, PointerInterface, "ParentType")).IsEqualTo(typeof(Run));
        await Assert.That(Prop(start, PointerInterface, "ParentType")).IsEqualTo(typeof(FixedDocument));
        await Assert.That(Invoke(inSecond, PointerInterface, "GetValue", TextElement.FontSizeProperty)).IsEqualTo(Invoke(inFirst, PointerInterface, "GetValue", TextElement.FontSizeProperty));
    }

    /// <summary>A document that is added to the sequence after the container was made extends the container.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADocumentAddedLaterExtendsTheContainer()
    {
        var sequence = Sequence(Document([Label("AAA", FirstTop)]));
        var container = Container(sequence);
        var oldEnd = Prop(container, ContainerInterface, EndProperty)!;

        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(OneParagraphSymbols);
        AddDocument(sequence, Document([Label("BBB", FirstTop)]));

        await Assert.That((int)Prop(container, ContainerInterface, SymbolCountProperty)!).IsEqualTo(DocumentCount * OneParagraphSymbols);
        await Assert.That(Prop(container, ContainerInterface, EndProperty)).IsNotSameReferenceAs(oldEnd);
        await Assert.That(Walk(container)).IsEqualTo(TwoParagraphWalk);
    }

    /// <summary>A sequence without documents has one position and nothing to walk.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EmptySequencesHaveNothingToWalk()
    {
        var empty = Container(new());
        var emptyStart = Prop(empty, ContainerInterface, StartProperty)!;
        var emptyEnd = Prop(empty, ContainerInterface, EndProperty)!;
        FixedDocumentSequence sequence = new();
        var withDocument = Container(sequence);
        AddDocument(sequence, Document([Label("AAA", FirstTop)]));

        await Assert.That((int)Prop(empty, ContainerInterface, SymbolCountProperty)!).IsEqualTo(0);
        await Assert.That((int)Invoke(emptyStart, PointerInterface, CompareToMethod, emptyEnd)!).IsEqualTo(0);
        await Assert.That(Invoke(emptyStart, PointerInterface, ContextMethod, LogicalDirection.Forward)!.ToString()).IsEqualTo(NoneContext);
        await Assert.That(Invoke(emptyStart, PointerInterface, GetNextMethod, LogicalDirection.Forward)).IsNull();
        await Assert.That((int)Prop(withDocument, ContainerInterface, SymbolCountProperty)!).IsEqualTo(OneParagraphSymbols);
        await Assert.That(Walk(withDocument)).IsEqualTo("ElementStart,ElementStart,ElementStart,Text:3,ElementEnd,ElementEnd,ElementEnd,None");
    }

    /// <summary>The text view of a page of the sequence shows the page as one segment of positions of the sequence and finds positions in its own document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewOfAPageAnswersPositionsOfTheSequence()
    {
        var sequence = Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)]));
        var container = Container(sequence);
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var page = sequence.DocumentPaginator.GetPage(1);
        await Assert.That(page.Visual).IsNotNull();
        var view = ((IServiceProvider)page).GetService(FrameworkType(ViewInterface))!;
        var segments = (IList)Prop(view, ViewInterface, TextSegmentsProperty)!;
        var segmentStart = Get(segments[0]!, StartProperty)!;
        var segmentEnd = Get(segments[0]!, EndProperty)!;
        var hit = Invoke(view, ViewInterface, "GetTextPositionFromPoint", new Point(Left + Half, FirstTop + (Em * Half)), false)!;
        var inFirst = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;
        var rectangle = (Rect)Invoke(view, ViewInterface, "GetRectangleFromTextPosition", hit)!;
        var line = Invoke(view, ViewInterface, "GetLineRange", hit)!;

        await Assert.That(view.GetType().Name).IsEqualTo("DocumentSequenceTextView");
        await Assert.That(((IServiceProvider)page).GetService(FrameworkType(ViewInterface))).IsSameReferenceAs(view);
        await Assert.That(Prop(view, ViewInterface, TextContainerProperty)).IsSameReferenceAs(container);
        await Assert.That(segments.Count).IsEqualTo(1);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, segmentStart)!).IsEqualTo(OneParagraphSymbols);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, segmentEnd)!).IsEqualTo(DocumentCount * OneParagraphSymbols);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, hit)!).IsEqualTo(OneParagraphSymbols + SymbolsBeforeText);
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, hit)!).IsTrue();
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, inFirst)!).IsFalse();
        await Assert.That(rectangle.IsEmpty).IsFalse();
        await Assert.That((bool)Invoke(view, ViewInterface, "IsAtCaretUnitBoundary", hit)!).IsTrue();
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, Get(line, StartProperty)!)!).IsEqualTo(OneParagraphSymbols + SymbolsBeforeText);
        await Assert.That((int)Invoke(start, PointerInterface, OffsetMethod, Get(line, EndProperty)!)!).IsEqualTo(OneParagraphSymbols + SymbolsBeforeText + LabelLength);
        await Assert.That((bool)Prop(view, ViewInterface, "IsValid")!).IsTrue();
    }

    /// <summary>The next caret unit of the view of a page is a position of the sequence, one character on, and the backspace position is one character back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CaretUnitsOfThePageViewAreSequencePositions()
    {
        var sequence = Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)]));
        var container = Container(sequence);
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var view = ((IServiceProvider)sequence.DocumentPaginator.GetPage(0)).GetService(FrameworkType(ViewInterface))!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText + 1, LogicalDirection.Forward)!;

        var next = Invoke(view, ViewInterface, "GetNextCaretUnitPosition", inside, LogicalDirection.Forward)!;

        await Assert.That(Prop(next, PointerInterface, TextContainerProperty)).IsSameReferenceAs(container);
        await Assert.That((int)Invoke(inside, PointerInterface, OffsetMethod, next)!).IsEqualTo(1);
        var back = Invoke(view, ViewInterface, "GetBackspaceCaretUnitPosition", inside)!;
        await Assert.That(Prop(back, PointerInterface, TextContainerProperty)).IsSameReferenceAs(container);
        await Assert.That((int)Invoke(inside, PointerInterface, OffsetMethod, back)!).IsEqualTo(-1);
    }

    /// <summary>The view of the container shows the segments of all documents, contains the positions of every document and has no point to look at.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewOfTheContainerCoversAllDocuments()
    {
        var container = Container(Sequence(Document([Label("AAA", FirstTop)]), Document([Label("BBB", FirstTop)])));
        var view = Prop(container, ContainerInterface, "TextView")!;
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var end = Prop(container, ContainerInterface, EndProperty)!;
        var inSecond = Invoke(start, PointerInterface, CreatePointerMethod, OneParagraphSymbols + SymbolsBeforeText + 1, LogicalDirection.Forward)!;

        await Assert.That(((IList)Prop(view, ViewInterface, TextSegmentsProperty)!).Count).IsEqualTo(DocumentCount);
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, start)!).IsTrue();
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, end)!).IsTrue();
        await Assert.That((bool)Invoke(view, ViewInterface, ContainsMethod, inSecond)!).IsTrue();
        await Assert.That(((Rect)Invoke(view, ViewInterface, "GetRectangleFromTextPosition", inSecond)!).IsEmpty).IsFalse();
        await Assert.That(ThrownBy(view, "GetTextPositionFromPoint", new Point(1, 1), true, ViewInterface)).IsEqualTo(typeof(NotSupportedException));
        await Assert.That((bool)Prop(inSecond, PointerInterface, "HasValidLayout")!).IsTrue();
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
                _ = text.Append(':').Append((int)Invoke(pointer, PointerInterface, "GetTextRunLength", LogicalDirection.Forward)!);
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
    private static object? InvokeRaw(object target, string type, string method, object?[] arguments)
    {
        foreach (var candidate in FrameworkType(type).GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (candidate.Name == method && AcceptsArguments(candidate, arguments))
            {
                return candidate.Invoke(target, arguments);
            }
        }

        throw new MissingMethodException(type, method);
    }

    /// <summary>Tells whether a method takes arguments of the types of the given ones, so that overloads that differ in the type of one parameter are told apart.</summary>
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
            var type = parameters[index].ParameterType;
            if (arguments[index] is { } value && !(type.IsByRef ? type.GetElementType()! : type).IsInstanceOfType(value))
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

    /// <summary>Gets the text container of a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <returns>The container.</returns>
    private static object Container(FixedDocumentSequence sequence) => ((IServiceProvider)sequence).GetService(FrameworkType(ContainerInterface))!;

    /// <summary>Gets the first position of the text container of a document of a sequence.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="index">The index of the document.</param>
    /// <returns>The position.</returns>
    private static object ChildContainerStart(FixedDocumentSequence sequence, int index) =>
        Prop(((IServiceProvider)sequence.References[index].GetDocument(false)!).GetService(FrameworkType(ContainerInterface))!, ContainerInterface, StartProperty)!;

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

    /// <summary>Creates a document of one page.</summary>
    /// <param name="elements">The elements of the page in markup order.</param>
    /// <returns>The document.</returns>
    private static FixedDocument Document(UIElement[] elements)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var element in elements)
        {
            _ = page.Children.Add(element);
        }

        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        return document;
    }

    /// <summary>Creates a sequence of documents.</summary>
    /// <param name="documents">The documents.</param>
    /// <returns>The sequence.</returns>
    private static FixedDocumentSequence Sequence(params FixedDocument[] documents)
    {
        var sequence = new FixedDocumentSequence();
        foreach (var document in documents)
        {
            AddDocument(sequence, document);
        }

        return sequence;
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
}
#endif

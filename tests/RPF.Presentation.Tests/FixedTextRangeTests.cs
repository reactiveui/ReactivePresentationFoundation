// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the range and the selection of a fixed text container: both are made of frozen positions of the container (<c>ITextPointer</c>), so that
/// find, annotations, the text pattern of UI Automation and the viewer share them, and the container gives the places of the text that they stand for.
/// </summary>
[NotInParallel]
public sealed class FixedTextRangeTests
{
    /// <summary>The namespace of the internal text object model types.</summary>
    private const string DocumentsNamespace = "System.Windows.Documents.";

    /// <summary>The name of the interface of the positions.</summary>
    private const string PointerInterface = "ITextPointer";

    /// <summary>The name of the interface of the containers.</summary>
    private const string ContainerInterface = "ITextContainer";

    /// <summary>The name of the property that gives the first position of a container or a range.</summary>
    private const string StartProperty = "Start";

    /// <summary>The name of the property that gives the last position of a container or a range.</summary>
    private const string EndProperty = "End";

    /// <summary>The name of the method that compares two positions.</summary>
    private const string CompareToMethod = "CompareTo";

    /// <summary>The name of the method that creates a position.</summary>
    private const string CreatePointerMethod = "CreatePointer";

    /// <summary>The name of the method of the container that reads the text of a range.</summary>
    private const string GetTextMethod = "GetText";

    /// <summary>The name of the method of the container that gives the range of all text.</summary>
    private const string GetAllRangeMethod = "GetAllRange";

    /// <summary>The name of the method of the container that gives the place of the text at the start of a position.</summary>
    private const string StartPlaceMethod = "GetStartPlace";

    /// <summary>The name of the method of the container that gives the place of the text at the end of a position.</summary>
    private const string EndPlaceMethod = "GetEndPlace";

    /// <summary>The name of the flag of a range that tells that it includes the break after the last run.</summary>
    private const string IncludesFlowEndProperty = "IncludesFlowEnd";

    /// <summary>The name of the property of an internal position that tells whether it is frozen.</summary>
    private const string IsFrozenProperty = "IsFrozen";

    /// <summary>The name of the property of an internal position that gives its container.</summary>
    private const string ContainerProperty = "TextContainer";

    /// <summary>The name of the property of a range that tells whether it is empty.</summary>
    private const string IsEmptyProperty = "IsEmpty";

    /// <summary>The name of the type of a range.</summary>
    private const string RangeType = "FixedTextRange";

    /// <summary>The name of the type of the search options.</summary>
    private const string FindFlagsType = "FindFlags";

    /// <summary>The name of the type of the movements.</summary>
    private const string MovementType = "FixedTextMovement";

    /// <summary>The place of the last character of the one paragraph test page: page, run and offset.</summary>
    private const string LastCharacterEnd = "0,0,3";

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

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of symbols before the first character of a one paragraph page: the starts of the section, the paragraph and the run.</summary>
    private const int SymbolsBeforeText = 3;

    /// <summary>The offset of the gap between the two paragraphs of the two paragraph page: after the starts, the three characters and the ends of the run and the paragraph.</summary>
    private const int GapOffset = 8;

    /// <summary>The offset of the second character of the one paragraph page.</summary>
    private const int SecondCharacter = SymbolsBeforeText + 1;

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

    /// <summary>The range of all text of a container holds frozen positions of the container and reads all the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheRangeOfAllTextHoldsFrozenPositionsOfTheContainer()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var range = Call(container, GetAllRangeMethod)!;
        var start = Get(range, StartProperty)!;
        var end = Get(range, EndProperty)!;

        await Assert.That((bool)Prop(start, PointerInterface, IsFrozenProperty)!).IsTrue();
        await Assert.That((bool)Prop(end, PointerInterface, IsFrozenProperty)!).IsTrue();
        await Assert.That(Prop(start, PointerInterface, ContainerProperty)).IsSameReferenceAs(container);
        await Assert.That(Prop(end, PointerInterface, ContainerProperty)).IsSameReferenceAs(container);
        await Assert.That(ReadText(container, range)).IsEqualTo("AAA");
        await Assert.That((bool)Get(range, IsEmptyProperty)!).IsFalse();
    }

    /// <summary>A range between the first and the last symbol of the container reads all text, as the symbols lead to the first and the last character.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ARangeBetweenTheEdgesOfTheContainerReadsAllText()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var range = NewRange(Prop(container, ContainerInterface, StartProperty)!, Prop(container, ContainerInterface, EndProperty)!);

        await Assert.That(ReadText(container, range)).IsEqualTo("AAA");
        await Assert.That(Place(container, StartPlaceMethod, Get(range, StartProperty)!)).IsEqualTo("0,0,0");
        await Assert.That(Place(container, EndPlaceMethod, Get(range, EndProperty)!)).IsEqualTo(LastCharacterEnd);
    }

    /// <summary>A range orders its ends, is empty when they are at the same place, and equals a range of the same places with the same flag.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ARangeOrdersItsEndsAndComparesPlacesAndFlags()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var first = Invoke(start, PointerInterface, CreatePointerMethod, SecondCharacter, LogicalDirection.Forward)!;
        var second = Invoke(start, PointerInterface, CreatePointerMethod, SecondCharacter + 1, LogicalDirection.Forward)!;
        var ordered = NewRange(first, second);
        var reversed = NewRange(second, first);
        var empty = NewRange(first, first);
        var flagged = NewRange(first, second);
        _ = FrameworkType(RangeType).GetProperty(IncludesFlowEndProperty, BindingFlags.Instance | BindingFlags.NonPublic)!.SetMethod!.Invoke(flagged, [true]);

        await Assert.That((int)Invoke(Get(reversed, StartProperty)!, PointerInterface, CompareToMethod, first)!).IsEqualTo(0);
        await Assert.That((int)Invoke(Get(reversed, EndProperty)!, PointerInterface, CompareToMethod, second)!).IsEqualTo(0);
        await Assert.That(RangesEqual(ordered, reversed)).IsTrue();
        await Assert.That((bool)Get(empty, IsEmptyProperty)!).IsTrue();
        await Assert.That((bool)Get(ordered, IsEmptyProperty)!).IsFalse();
        await Assert.That(RangesEqual(ordered, empty)).IsFalse();
        await Assert.That(RangesEqual(ordered, flagged)).IsFalse();
        await Assert.That(ReadText(container, ordered)).IsEqualTo("A");
        await Assert.That(ReadText(container, empty)).IsEqualTo(string.Empty);
    }

    /// <summary>A position between two paragraphs stands for the first character of the next paragraph at the start of a range and for the last character of the previous one at its end.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PositionsBetweenParagraphsResolveToTheTextAroundThem()
    {
        var container = Container(Host([Label("AAA", FirstTop), Label("BBB", FirstTop + ParagraphPitch)]));
        var gap = Invoke(Prop(container, ContainerInterface, StartProperty)!, PointerInterface, CreatePointerMethod, GapOffset, LogicalDirection.Forward)!;

        await Assert.That(Place(container, StartPlaceMethod, gap)).IsEqualTo("0,1,0");
        await Assert.That(Place(container, EndPlaceMethod, gap)).IsEqualTo(LastCharacterEnd);
        await Assert.That(ReadText(container, NewRange(Prop(container, ContainerInterface, StartProperty)!, gap))).IsEqualTo("AAA");
    }

    /// <summary>A document without text has no range of all text and an empty range of nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ADocumentWithoutTextHasOnlyAnEmptyRange()
    {
        var container = Container(Host([]));
        var empty = Call(container, "GetEmptyRange")!;

        await Assert.That(Call(container, GetAllRangeMethod)).IsNull();
        await Assert.That((bool)Get(empty, IsEmptyProperty)!).IsTrue();
        await Assert.That(ReadText(container, empty)).IsEqualTo(string.Empty);
    }

    /// <summary>A search gives a range of positions of the container whose text is the match.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindGivesARangeOfPositions()
    {
        var container = Container(Host([Label("AABBA", FirstTop)]));
        var all = Call(container, GetAllRangeMethod)!;
        var pointer = FrameworkType(PointerInterface);
        var find = ContainerMethod(container, "Find", typeof(string), FrameworkType(FindFlagsType), typeof(CultureInfo), pointer, pointer);
        var match = find.Invoke(container, ["BB", Enum.ToObject(FrameworkType(FindFlagsType), 0), CultureInfo.InvariantCulture, Get(all, StartProperty), Get(all, EndProperty)])!;
        var missing = find.Invoke(container, ["CC", Enum.ToObject(FrameworkType(FindFlagsType), 0), CultureInfo.InvariantCulture, Get(all, StartProperty), Get(all, EndProperty)]);

        await Assert.That(ReadText(container, match)).IsEqualTo("BB");
        await Assert.That((bool)Prop(Get(match, StartProperty)!, PointerInterface, IsFrozenProperty)!).IsTrue();
        await Assert.That(missing).IsNull();
    }

    /// <summary>A movement gives a position of the container at the place that it reaches.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AMovementGivesAPositionAtTheReachedPlace()
    {
        var container = Container(Host([Label("AAA", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var inside = Invoke(start, PointerInterface, CreatePointerMethod, SecondCharacter, LogicalDirection.Forward)!;
        var move = ContainerMethod(container, "Move", FrameworkType(PointerInterface), FrameworkType(MovementType));
        var next = move.Invoke(container, [inside, Enum.Parse(FrameworkType(MovementType), "NextCharacter")])!;
        var documentEnd = move.Invoke(container, [inside, Enum.Parse(FrameworkType(MovementType), "DocumentEnd")])!;

        await Assert.That(Place(container, StartPlaceMethod, next)).IsEqualTo("0,0,2");
        await Assert.That(Place(container, EndPlaceMethod, documentEnd)).IsEqualTo(LastCharacterEnd);
        await Assert.That(Prop(next, PointerInterface, ContainerProperty)).IsSameReferenceAs(container);
    }

    /// <summary>A selection keeps the positions that it was made from and its range, and clearing it leaves nothing selected.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ASelectionKeepsItsAnchorAndActivePositions()
    {
        var container = Container(Host([Label("ABC", FirstTop)]));
        var start = Prop(container, ContainerInterface, StartProperty)!;
        var anchor = Invoke(start, PointerInterface, CreatePointerMethod, SecondCharacter + 1, LogicalDirection.Forward)!;
        var active = Invoke(start, PointerInterface, CreatePointerMethod, SymbolsBeforeText, LogicalDirection.Forward)!;
        var select = ContainerMethod(container, "Select", FrameworkType(PointerInterface), FrameworkType(PointerInterface));
        _ = select.Invoke(container, [anchor, active]);
        var selection = Get(container, "Selection")!;

        await Assert.That(ReadText(container, selection)).IsEqualTo("AB");
        await Assert.That((int)Invoke(Get(Get(container, nameof(TextSelection))!, "AnchorPosition")!, PointerInterface, CompareToMethod, anchor)!).IsEqualTo(0);
        await Assert.That((int)Invoke(Get(Get(container, nameof(TextSelection))!, "MovingPosition")!, PointerInterface, CompareToMethod, active)!).IsEqualTo(0);
        await Assert.That((int)Invoke(Get(selection, StartProperty)!, PointerInterface, CompareToMethod, active)!).IsEqualTo(0);
        await Assert.That((int)Invoke(Get(selection, EndProperty)!, PointerInterface, CompareToMethod, anchor)!).IsEqualTo(0);

        var methods = container.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic);
        var clear = Array.Find(methods, static method => method.Name == "Select" && method.GetParameters().Length == 1)!;
        _ = clear.Invoke(container, [null]);
        await Assert.That(Get(container, "Selection")).IsNull();
    }

    /// <summary>Reads the text of a range through the container.</summary>
    /// <param name="container">The container.</param>
    /// <param name="range">The range.</param>
    /// <returns>The text.</returns>
    private static string ReadText(object container, object range) =>
        (string)ContainerMethod(container, GetTextMethod, FrameworkType(RangeType)).Invoke(container, [range])!;

    /// <summary>Finds a non-public method of a container by the types of its parameters.</summary>
    /// <param name="container">The container.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameters">The types of the parameters.</param>
    /// <returns>The method.</returns>
    private static MethodInfo ContainerMethod(object container, string name, params Type[] parameters) =>
        container.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, parameters)!;

    /// <summary>Gives the place that a container finds for a position as page, run and offset.</summary>
    /// <param name="container">The container.</param>
    /// <param name="method">The name of the method that resolves the place.</param>
    /// <param name="pointer">The position.</param>
    /// <returns>The three numbers separated by commas.</returns>
    private static string Place(object container, string method, object pointer)
    {
        var place = container.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(container, [pointer])!;
        return $"{Get(place, nameof(Page))},{Get(place, nameof(Run))},{Get(place, "Offset")}";
    }

    /// <summary>Compares two boxed ranges by the value equality of the range type.</summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>True when they are equal.</returns>
    private static bool RangesEqual(object left, object right) => left.Equals(right);

    /// <summary>Creates a range of two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>The boxed range.</returns>
    private static object NewRange(object left, object right) =>
        Activator.CreateInstance(FrameworkType(RangeType), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [left, right], null)!;

    /// <summary>Calls a method of a container that has no overloads.</summary>
    /// <param name="target">The object.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Call(object target, string method, params object?[] arguments) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, arguments);

    /// <summary>Calls a method of an internal interface of the text object model.</summary>
    /// <param name="target">The object.</param>
    /// <param name="type">The name of the interface.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? Invoke(object target, string type, string method, params object?[] arguments)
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

    /// <summary>Gets a non-public instance property.</summary>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? Get(object target, string name) => target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(target);

    /// <summary>Gets the text container of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) => ((IServiceProvider)viewer.Document!).GetService(FrameworkType("FixedTextContainer"))!;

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

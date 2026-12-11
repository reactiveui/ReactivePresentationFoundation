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
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the flow order of a fixed document (<c>FixedFlowMap</c>, <c>FlowNode</c>, <c>FixedPageStructure</c> and <c>FixedLineResult</c>, made by
/// <c>FixedTextBuilder</c>) against the text runs and flow elements of the pages.
/// </summary>
[NotInParallel]
public sealed class FixedPageStructureTests
{
    /// <summary>The name of the internal type of the text container.</summary>
    private const string ContainerTypeName = "System.Windows.Documents.FixedTextContainer";

    /// <summary>The name of the internal type of the builder of the flow order.</summary>
    private const string BuilderTypeName = "System.Windows.Documents.FixedTextBuilder";

    /// <summary>The name of the method that gives the flow view of a page.</summary>
    private const string GetFlowMethod = "GetFlow";

    /// <summary>The name of the property that gives the address of the hyperlink of a text run.</summary>
    private const string NavigateUriProperty = "NavigateUri";

    /// <summary>The name of the method of the builder that loads a page.</summary>
    private const string LoadPageMethod = "LoadPage";

    /// <summary>The name of the property that gives the first flow node of a page.</summary>
    private const string FlowStartProperty = "FlowStart";

    /// <summary>The name of the property that gives the text runs of a page.</summary>
    private const string RunsProperty = "Runs";

    /// <summary>The name of the property that gives the position of a flow node.</summary>
    private const string FpProperty = "Fp";

    /// <summary>The name of the property that gives the length or page index of a flow node.</summary>
    private const string ValueProperty = "Value";

    /// <summary>The top of the path that no text lies below.</summary>
    private const double LeftoverTop = 250;

    /// <summary>The size of the path that no text lies below.</summary>
    private const double LeftoverSize = 20;

    /// <summary>The index of the last page of the three page test document.</summary>
    private const int LastPage = 2;

    /// <summary>The number of pages of the two page test document.</summary>
    private const int PagesInDocument = 2;

    /// <summary>The distance of the last flow node before the boundary from the end of the nodes.</summary>
    private const int NextToLast = 2;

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

    /// <summary>The number of lines of the test page.</summary>
    private const int ThreeLines = 3;

    /// <summary>The number of queries that warm the container up before the allocation is measured.</summary>
    private const int WarmUpQueries = 50;

    /// <summary>The number of queries whose allocation is measured.</summary>
    private const int MeasuredQueries = 1_000;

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

    /// <summary>A page that was read is the nodes of its flow elements and runs between the two boundary nodes: a start node, the section and the paragraph, the run, and their end nodes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APageIsTheNodesOfItsScopesBetweenTheBoundaries()
    {
        var viewer = Host([Label("AAA", FirstTop)]);
        var container = Container(viewer);
        var structure = Structure(container, 0);
        var nodes = Nodes(container);

        await Assert.That(Describe(nodes)).IsEqualTo("Boundary,Start,Start,Start,Run:3,End,End,End,Boundary");
        await Assert.That((bool)Get(structure, "Loaded")!).IsTrue();
        await Assert.That(Get(structure, FlowStartProperty)).IsSameReferenceAs(nodes[1]);
        await Assert.That(Get(structure, "FlowEnd")).IsSameReferenceAs(nodes[nodes.Count - NextToLast]);
        for (var index = 0; index < nodes.Count; index++)
        {
            await Assert.That((int)Get(nodes[index], FpProperty)!).IsEqualTo(index);
        }
    }

    /// <summary>The nodes of every page follow the flow view of the page: the same scopes in the same order, and one node for each text run with its place in the fixed order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheNodesFollowTheFlowViewOfEachPage()
    {
        var path = new Path { Data = new RectangleGeometry(new(Left, LeftoverTop, LeftoverSize, LeftoverSize)), Fill = Brushes.Transparent };
        FixedPage.SetNavigateUri(path, new("http://example.com/leftover"));
        var viewer = HostPages(
            [Label("AAA", FirstTop), Label("BBB", FirstTop + LinePitch), Label("CCC", FirstTop + ParagraphPitch), TestImage()],
            [Label("DDD", FirstTop), path]);
        var container = Container(viewer);
        var expected = new StringBuilder("Boundary");
        for (var page = 0; page < PagesInDocument; page++)
        {
            var flow = Call(container, GetFlowMethod, page)!;
            _ = expected.Append(',');
            AppendExpected(expected, Get(flow, "Root")!, (IList)Get(flow, RunsProperty)!);
        }

        _ = expected.Append(",Boundary");

        await Assert.That(Describe(Nodes(container))).IsEqualTo(expected.ToString());
        for (var page = 0; page < PagesInDocument; page++)
        {
            var flow = Call(container, GetFlowMethod, page)!;
            await AssertPlaces(container, Structure(container, page), (IList)Get(flow, RunsProperty)!);
        }
    }

    /// <summary>A text run that holds an image is an object node of one character, and a hyperlink that no run matched is a scope without text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ImagesAreObjectNodesAndLeftoverLinksAreEmptyScopes()
    {
        var path = new Path { Data = new RectangleGeometry(new(Left, LeftoverTop, LeftoverSize, LeftoverSize)), Fill = Brushes.Transparent };
        FixedPage.SetNavigateUri(path, new("http://example.com/leftover"));
        var container = Container(Host([Label("AAA", FirstTop), TestImage(), path]));
        _ = Structure(container, 0);

        var text = Describe(Nodes(container));

        await Assert.That(text).Contains("Object:1");
        await Assert.That(text).EndsWith("Start,Start,End,End,End,Boundary");
    }

    /// <summary>Pages that were not read are virtual nodes in the flow order, and reading a page puts its nodes in the place of its node whatever the order of reading.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PagesThatWereNotReadAreVirtualAndKeepTheirPlace()
    {
        var viewer = HostPages([Label("AAA", FirstTop)], [Label("BBB", FirstTop)], [Label("CCC", FirstTop)]);
        var container = Container(viewer);

        _ = Structure(container, LastPage);
        var onlyLast = Describe(Nodes(container));
        _ = Structure(container, 0);
        var firstAndLast = Describe(Nodes(container));
        _ = Structure(container, 1);
        var all = Describe(Nodes(container));

        await Assert.That(onlyLast).IsEqualTo("Boundary,Virtual:0,Virtual:1,Start,Start,Start,Run:3,End,End,End,Boundary");
        await Assert.That(firstAndLast).IsEqualTo("Boundary,Start,Start,Start,Run:3,End,End,End,Virtual:1,Start,Start,Start,Run:3,End,End,End,Boundary");
        await Assert.That(all).IsEqualTo("Boundary,Start,Start,Start,Run:3,End,End,End,Start,Start,Start,Run:3,End,End,End,Start,Start,Start,Run:3,End,End,End,Boundary");
        var nodes = Nodes(container);
        for (var index = 0; index < nodes.Count; index++)
        {
            await Assert.That((int)Get(nodes[index], FpProperty)!).IsEqualTo(index);
        }
    }

    /// <summary>Loading a page again takes the old nodes out of the flow order and keeps the nodes of the other pages in their places.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LoadingAPageAgainReplacesItsNodes()
    {
        var viewer = HostPages([Label("AAA", FirstTop)], [Label("BBB", FirstTop), Label("CCC", FirstTop + ParagraphPitch)]);
        var container = Container(viewer);
        var builder = Activator.CreateInstance(FrameworkType(BuilderTypeName), BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, [container], null)!;
        _ = Call(builder, "AddVirtualPage");
        _ = Call(builder, "AddVirtualPage");
        var first = Call(container, GetFlowMethod, 0)!;
        var second = Call(container, GetFlowMethod, 1)!;
        _ = Call(builder, LoadPageMethod, 1, second);
        _ = Call(builder, LoadPageMethod, 0, first);
        var map = Get(builder, "FixedFlowMap")!;
        var before = Describe(AllNodes(map));

        var again = Call(builder, LoadPageMethod, 1, second)!;
        var after = Describe(AllNodes(map));

        await Assert.That(after).IsEqualTo(before);
        await Assert.That((int)Get(map, "FlowCount")!).IsEqualTo(Count(before));
        await Assert.That((bool)Get(again, "Loaded")!).IsTrue();
        await Assert.That(AllNodes(map)[(int)Get(Get(again, FlowStartProperty)!, FpProperty)!]).IsSameReferenceAs(Get(again, FlowStartProperty));
    }

    /// <summary>Each group of runs on one line is a line of the page, one line for each line index of the runs, and the lines are found from a line by count and direction.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LinesAreTheGroupsOfRunsOfOneLine()
    {
        var viewer = Host([Label("AAA", FirstTop), Label("BBB", FirstTop + LinePitch), Label("CCC", FirstTop + ParagraphPitch)]);
        var container = Container(viewer);
        var structure = Structure(container, 0);
        var runs = (IList)Get(Call(container, GetFlowMethod, 0)!, RunsProperty)!;

        await Assert.That((int)Get(structure, "LineCount")!).IsEqualTo(ThreeLines);
        await Assert.That((int)Get(runs[runs.Count - 1]!, "Line")!).IsEqualTo(ThreeLines - 1);
        await Assert.That(Get(structure, "FirstLine")).IsNotNull();
        await Assert.That(NextLine(structure, 0, true)).IsNotNull();
        await Assert.That(NextLine(structure, ThreeLines - 1, true)).IsNull();
        await Assert.That(NextLine(structure, 0, false)).IsNull();
        await Assert.That(NextLine(structure, ThreeLines - 1, false)).IsNotNull();
        await Assert.That(NextLine(structure, 0, true, ThreeLines)).IsNull();
    }

    /// <summary>A page without text has no lines and its flow nodes are the scope of its section.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APageWithoutTextHasNoLines()
    {
        var container = Container(HostPages([Label("AAA", FirstTop)], []));
        var structure = Structure(container, 1);

        await Assert.That((int)Get(structure, "LineCount")!).IsEqualTo(0);
        await Assert.That(Get(structure, "FirstLine")).IsNull();
        await Assert.That(Describe(Nodes(container))).IsEqualTo("Boundary,Virtual:0,Start,End,Boundary");
    }

    /// <summary>Forgetting the text of the container starts the flow order again: pages are virtual until they are read.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InvalidatingTheContainerMakesAllPagesVirtualAgain()
    {
        var container = Container(HostPages([Label("AAA", FirstTop)], [Label("BBB", FirstTop)]));
        _ = Structure(container, 0);
        _ = Structure(container, 1);

        _ = Call(container, "Invalidate");

        await Assert.That(Describe(Nodes(container))).IsEqualTo("Boundary,Boundary");
        _ = Structure(container, 1);
        await Assert.That(Describe(Nodes(container))).IsEqualTo("Boundary,Virtual:0,Start,Start,Start,Run:3,End,End,End,Boundary");
    }

    /// <summary>Asking for a page that was read before, and for the number of pages, allocates nothing: the container reads the pages again only when they changed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task QueriesOfPagesThatWereReadAllocateNothing()
    {
        var container = Container(HostPages([Label("AAA", FirstTop)], [Label("BBB", FirstTop)]));
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = container.GetType();
        var structure = (Func<int, object?>)Delegate.CreateDelegate(typeof(Func<int, object?>), container, type.GetMethod("GetStructure", Flags)!);
        var pageCount = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), container, type.GetProperty("PageCount", Flags)!.GetMethod!);
        for (var warm = 0; warm < WarmUpQueries; warm++)
        {
            _ = structure(0);
            _ = structure(1);
            _ = pageCount();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var query = 0; query < MeasuredQueries; query++)
        {
            _ = structure(query % PagesInDocument);
            _ = pageCount();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(pageCount()).IsEqualTo(PagesInDocument);
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Gets the count of nodes in a description.</summary>
    /// <param name="description">The description.</param>
    /// <returns>The count.</returns>
    private static int Count(string description)
    {
        var count = 1;
        foreach (var character in description)
        {
            count += character == ',' ? 1 : 0;
        }

        return count;
    }

    /// <summary>Asks the structure of a page for the line some lines away.</summary>
    /// <param name="structure">The structure.</param>
    /// <param name="line">The line to start from.</param>
    /// <param name="forward">The direction.</param>
    /// <param name="count">The number of lines to go.</param>
    /// <returns>The nodes of the line; null when the page has not enough lines.</returns>
    private static object? NextLine(object structure, int line, bool forward, int count = 1)
    {
        object?[] arguments = [line, forward, count];
        return Call(structure, "GetNextLine", arguments);
    }

    /// <summary>Finds the end of the group of consecutive runs that join into one run node.</summary>
    /// <param name="runs">The text runs of the page.</param>
    /// <param name="index">The index of the first run of the group.</param>
    /// <param name="limit">The index after the last run of the flow element.</param>
    /// <returns>The index after the last run of the group.</returns>
    private static int JoinedRunEnd(IList runs, int index, int limit)
    {
        var end = index + 1;
        while (end < limit && JoinsRuns(runs[end - 1]!, runs[end]!))
        {
            end++;
        }

        return end;
    }

    /// <summary>Adds up the lengths of the texts of runs.</summary>
    /// <param name="runs">The text runs of the page.</param>
    /// <param name="start">The index of the first run.</param>
    /// <param name="end">The index after the last run.</param>
    /// <returns>The number of characters.</returns>
    private static int TextLength(IList runs, int start, int end)
    {
        var length = 0;
        for (var index = start; index < end; index++)
        {
            length += ((string)Get(runs[index]!, "Text")!).Length;
        }

        return length;
    }

    /// <summary>Tells whether two consecutive text runs have the same rich properties, so that they are one run node.</summary>
    /// <param name="first">The first run.</param>
    /// <param name="second">The run after it.</param>
    /// <returns>True when they join.</returns>
    private static bool JoinsRuns(object first, object second) =>
        Get(first, nameof(Glyphs)) is Glyphs firstGlyphs
        && Get(second, nameof(Glyphs)) is Glyphs secondGlyphs
        && Equals(Get(first, NavigateUriProperty), Get(second, NavigateUriProperty))
        && BitConverter.DoubleToInt64Bits(firstGlyphs.FontRenderingEmSize) == BitConverter.DoubleToInt64Bits(secondGlyphs.FontRenderingEmSize)
        && Equals(firstGlyphs.FontUri, secondGlyphs.FontUri)
        && (firstGlyphs.Fill as SolidColorBrush)?.Color == (secondGlyphs.Fill as SolidColorBrush)?.Color;

    /// <summary>Appends the expected nodes of a flow element: its scope, the scopes and text of its runs, and the elements below it.</summary>
    /// <param name="text">The text that collects the expected nodes.</param>
    /// <param name="element">The flow element.</param>
    /// <param name="runs">The text runs of the page.</param>
    private static void AppendExpected(StringBuilder text, object element, IList runs)
    {
        _ = text.Append("Start");
        if (Get(element, "Kind")!.ToString() == "Link")
        {
            _ = text.Append(",Start,End");
        }

        var first = (int)Get(element, "FirstRun")!;
        var count = (int)Get(element, "RunCount")!;
        Uri? linkUri = null;
        var inLink = false;
        var index = first;
        while (index < first + count)
        {
            var run = runs[index]!;
            var groupEnd = JoinedRunEnd(runs, index, first + count);
            var groupLength = TextLength(runs, index, groupEnd);

            var uri = (Uri?)Get(run, NavigateUriProperty);
            if (inLink && !Equals(linkUri, uri))
            {
                _ = text.Append(",End");
                inLink = false;
            }

            if (!inLink && uri is not null)
            {
                _ = text.Append(",Start");
                linkUri = uri;
                inLink = true;
            }

            _ = text.Append(Get(run, nameof(Glyphs)) is null ? $",Start,Object:{groupLength},End" : $",Start,Run:{groupLength},End");
            index = groupEnd;
        }

        if (inLink)
        {
            _ = text.Append(",End");
        }

        foreach (var child in (IEnumerable)Get(element, "Children")!)
        {
            _ = text.Append(',');
            AppendExpected(text, child, runs);
        }

        _ = text.Append(",End");
    }

    /// <summary>Checks that the nodes of a page list the places of the runs of the page in the fixed order, in order.</summary>
    /// <param name="container">The container.</param>
    /// <param name="structure">The structure of the page.</param>
    /// <param name="runs">The text runs of the page.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertPlaces(object container, object structure, IList runs)
    {
        var start = (int)Get(Get(structure, FlowStartProperty)!, FpProperty)!;
        var end = (int)Get(Get(structure, "FlowEnd")!, FpProperty)!;
        var all = Nodes(container);
        var next = 0;
        for (var fp = start; fp <= end; fp++)
        {
            var node = all[fp];
            if (Get(node, "FixedSomElements") is not IList places)
            {
                continue;
            }

            var offset = 0;
            for (var placeIndex = 0; placeIndex < places.Count; placeIndex++)
            {
                var place = places[placeIndex]!;
                var run = runs[next]!;
                await Assert.That((int)Get(place, "RunIndex")!).IsEqualTo(next);
                await Assert.That(Get(place, "FixedNode")).IsEqualTo(Get(run, "Node"));
                await Assert.That((int)Get(place, "StartIndex")!).IsEqualTo((int)Get(run, "StartIndex")!);
                await Assert.That(Get(place, "FlowNode")).IsSameReferenceAs(node);
                await Assert.That((int)Get(place, "OffsetInFlowNode")!).IsEqualTo(offset);
                offset += ((string)Get(run, "Text")!).Length;
                next++;
            }

            await Assert.That((int)Get(node, ValueProperty)!).IsEqualTo(offset);
        }

        await Assert.That(next).IsEqualTo(runs.Count);
    }

    /// <summary>Reads all nodes of a map in flow order.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The nodes.</returns>
    private static List<object> AllNodes(object map)
    {
        var indexer = map.GetType().GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var count = (int)Get(map, "FlowCount")!;
        List<object> nodes = [with(count)];
        for (var fp = 0; fp < count; fp++)
        {
            nodes.Add(indexer.GetValue(map, [fp])!);
        }

        return nodes;
    }

    /// <summary>Reads the nodes of the flow order of a container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The nodes.</returns>
    private static List<object> Nodes(object container)
    {
        var builder = Get(container, "FixedTextBuilder")!;
        var map = Get(builder, "FixedFlowMap")!;
        return AllNodes(map);
    }

    /// <summary>Describes nodes as their kinds, with the number of characters of runs and objects and the page of virtual nodes.</summary>
    /// <param name="nodes">The nodes.</param>
    /// <returns>The kinds separated by commas.</returns>
    private static string Describe(List<object> nodes)
    {
        var text = new StringBuilder();
        for (var index = 0; index < nodes.Count; index++)
        {
            var type = Get(nodes[index], nameof(Type))!.ToString()!;
            _ = text.Append(index > 0 ? "," : string.Empty).Append(type);
            if (type is "Run" or "Object" or "Virtual")
            {
                _ = text.Append(':').Append((int)Get(nodes[index], ValueProperty)!);
            }
        }

        return text.ToString();
    }

    /// <summary>Gets the structure of a page and so reads the page.</summary>
    /// <param name="container">The container.</param>
    /// <param name="page">The page index.</param>
    /// <returns>The structure.</returns>
    private static object Structure(object container, int page) => Call(container, "GetStructure", page)!;

    /// <summary>Gets the text container of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) => ((IServiceProvider)viewer.Document!).GetService(FrameworkType(ContainerTypeName))!;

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

    /// <summary>Finds a type of the framework assembly.</summary>
    /// <param name="name">The full name.</param>
    /// <returns>The type.</returns>
    private static Type FrameworkType(string name) => typeof(FixedPage).Assembly.GetType(name, true)!;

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

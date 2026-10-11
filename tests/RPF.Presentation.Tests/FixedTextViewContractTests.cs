// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the caret units and the tight bounding geometry that the text view of a fixed page gives, as <c>FixedTextView</c> does through <c>ITextView</c>.</summary>
[NotInParallel]
public sealed class FixedTextViewContractTests
{
    /// <summary>The caret stops of a three character run that has no stop before its second character: the bits 1010 of one hexadecimal digit.</summary>
    private const string SkipSecond = "A";

    /// <summary>The name of the internal type of a place in the text of a page.</summary>
    private const string PositionTypeName = "System.Windows.Documents.FixedTextPosition";

    /// <summary>The name of the internal interface of a text view.</summary>
    private const string TextViewTypeName = "System.Windows.Documents.ITextView";

    /// <summary>The name of the internal interface of a text position.</summary>
    private const string PointerTypeName = "System.Windows.Documents.ITextPointer";

    /// <summary>The name of the view method that tells whether a position is at the edge of a caret unit.</summary>
    private const string BoundaryMethod = "IsAtCaretUnitBoundary";

    /// <summary>The name of the view method that gives the next caret unit position.</summary>
    private const string NextMethod = "GetNextCaretUnitPosition";

    /// <summary>The name of the view method that gives the tight bounding geometry.</summary>
    private const string TightMethod = "GetTightBoundingGeometryFromTextPositions";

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

    /// <summary>The top of the text.</summary>
    private const double Top = 10;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of characters of the test text.</summary>
    private const int Length = 3;

    /// <summary>The offset of the third character.</summary>
    private const int Third = 2;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Selecting by one character moves over a caret unit of several characters, and by one character when the run has no caret stops.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectingByCharacterMovesByCaretUnits()
    {
        var withStops = Host(SkipSecond);
        EditingCommands.SelectRightByCharacter.Execute(null, withStops);
        ApplicationCommands.Copy.Execute(null, withStops);
        var skipped = Clipboard.GetText();
        var plain = Host(null);
        EditingCommands.SelectRightByCharacter.Execute(null, plain);
        ApplicationCommands.Copy.Execute(null, plain);

        await Assert.That(skipped).IsEqualTo("AB");
        await Assert.That(Clipboard.GetText()).IsEqualTo("A");
    }

    /// <summary>The view answers which positions are at the edge of a caret unit and where the next unit starts, in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewKnowsTheEdgesOfCaretUnits()
    {
        var container = Container(Host(SkipSecond));
        var view = View(container);

        await Assert.That((bool)CallView(view, BoundaryMethod, Position(container, 0))!).IsTrue();
        await Assert.That((bool)CallView(view, BoundaryMethod, Position(container, 1))!).IsFalse();
        await Assert.That((bool)CallView(view, BoundaryMethod, Position(container, Third))!).IsTrue();
        await Assert.That((bool)CallView(view, BoundaryMethod, Position(container, Length))!).IsTrue();
        await Assert.That(IsSame(CallView(view, NextMethod, Position(container, 0), LogicalDirection.Forward)!, Position(container, Third))).IsTrue();
        await Assert.That(IsSame(CallView(view, NextMethod, Position(container, Length), LogicalDirection.Backward)!, Position(container, Third))).IsTrue();
        await Assert.That(IsSame(CallView(view, NextMethod, Position(container, Third), LogicalDirection.Backward)!, Position(container, 0))).IsTrue();
    }

    /// <summary>The tight bounding geometry of a range is the rectangles that its characters cover on the page, and is empty for an empty range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheViewGivesTheTightBoundingGeometryOfARange()
    {
        var container = Container(Host(null));
        var view = View(container);

        var whole = (Geometry)CallView(view, TightMethod, Position(container, 0), Position(container, Length))!;
        var half = (Geometry)CallView(view, TightMethod, Position(container, 0), Position(container, 1))!;
        var none = (Geometry)CallView(view, TightMethod, Position(container, 1), Position(container, 1))!;

        await Assert.That(whole.Bounds.Width).IsGreaterThan(0);
        await Assert.That(whole.Bounds.Left).IsGreaterThanOrEqualTo(Left - 1);
        await Assert.That(half.Bounds.Width).IsLessThan(whole.Bounds.Width);
        await Assert.That(none.Bounds.IsEmpty || none.Bounds.Width == 0).IsTrue();
    }

    /// <summary>Creates a position on the first run of the first page, which clings to the character at it, or to the one before it at the end of the run.</summary>
    /// <param name="container">The text container.</param>
    /// <param name="offset">The offset in the run.</param>
    /// <returns>The position.</returns>
    private static object Position(object container, int offset)
    {
        var place = Activator.CreateInstance(typeof(FixedPage).Assembly.GetType(PositionTypeName, true)!, 0, 0, offset)!;
        return container.GetType().GetMethod("CreateFrozenPointer", BindingFlags.Instance | BindingFlags.NonPublic, [place.GetType()])!.Invoke(container, [place])!;
    }

    /// <summary>Gets whether two positions are at the same place of the text.</summary>
    /// <param name="left">One position.</param>
    /// <param name="right">The other position.</param>
    /// <returns>True when neither is before the other.</returns>
    private static bool IsSame(object left, object right)
    {
        var pointerType = typeof(FixedPage).Assembly.GetType(PointerTypeName, true)!;
        return (int)pointerType.GetMethod("CompareTo", [pointerType])!.Invoke(left, [right])! == 0;
    }

    /// <summary>Gets the text container of the document of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static object Container(DocumentViewer viewer) =>
        ((IServiceProvider)viewer.Document!).GetService(typeof(FixedPage).Assembly.GetType("System.Windows.Documents.FixedTextContainer", true)!)!;

    /// <summary>Gets the text view of the first page of a document.</summary>
    /// <param name="container">The text container of the document.</param>
    /// <returns>The view.</returns>
    private static object View(object container) =>
        container.GetType().GetMethod("GetTextView", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(container, [0])!;

    /// <summary>Calls a method of the text view interface, as WPF's editor calls the view.</summary>
    /// <param name="view">The view.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static object? CallView(object view, string method, params object[] arguments) =>
        typeof(FixedPage).Assembly.GetType(TextViewTypeName, true)!.GetMethod(method)!.Invoke(view, arguments);

    /// <summary>Hosts a viewer of a one page document with one line of text, and lays it out.</summary>
    /// <param name="caretStops">The caret stops of the glyph run, or null for none.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer Host(string? caretStops)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = "ABC", FontRenderingEmSize = Em, Fill = Brushes.Black };
        if (caretStops is not null)
        {
            glyphs.CaretStops = caretStops;
        }

        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, Top);
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(glyphs);
        var document = new FixedDocument();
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace System.Windows.Documents;

/// <summary>
/// One pagination of a document for one page geometry: it lays the document out once (once more for each pass that moves figures), cuts the layout into columns,
/// and can do so in slices of time so that a long document does not block the dispatcher.
/// </summary>
internal sealed class FlowPaginationRun
{
    /// <summary>The phase in which nothing was done yet.</summary>
    private const int PhaseStart = 0;

    /// <summary>The phase in which the editor with the copy of the document is created and the layout starts.</summary>
    private const int PhaseBeginLayout = 1;

    /// <summary>The phase in which the blocks of the document are laid out in slices.</summary>
    private const int PhaseLayout = 2;

    /// <summary>The phase in which the layout is taken, cut into columns and checked for figures.</summary>
    private const int PhaseEndLayout = 3;

    /// <summary>The phase in which everything is done.</summary>
    private const int PhaseDone = 4;

    /// <summary>The share of the width that a page margin adjustment gives back to avoid a column that is one pixel too narrow (FlowDocumentPage.FormatFinite).</summary>
    private const double MarginAdjustmentDrift = 100;

    /// <summary>The number of times the layout is repeated at most to find the vertical place of figures.</summary>
    private const int MaxFigurePasses = 3;

    /// <summary>Stores the document that is paginated.</summary>
    private readonly FlowDocument _document;

    /// <summary>Stores what the run does next.</summary>
    private int _phase;

    /// <summary>Stores the number of times the layout was repeated for figures.</summary>
    private int _figurePass;

    /// <summary>Stores the hints of the layout before the current one, which tells a layout that alternates between two sets of hints.</summary>
    private FlowFigureHints? _earlierHints;

    /// <summary>Stores the editor that holds the document being laid out.</summary>
    private RichTextBox? _host;

    /// <summary>Stores the layout that is being built in slices.</summary>
    private RichTextBox.IncrementalLayout? _layout;

    /// <summary>Stores the pagination of an earlier revision of the document that the blocks at the start of the document that did not change are taken from, or null.</summary>
    private FlowPaginationBaseline? _baseline;

    /// <summary>Stores the number of top level blocks that the layout took from the baseline.</summary>
    private int _reusedBlocks;

    /// <summary>Initializes a new instance of the <see cref="FlowPaginationRun"/> class.</summary>
    /// <param name="document">The document to paginate.</param>
    /// <param name="actualSize">The size of the pages after the page properties of the document were applied.</param>
    /// <param name="key">The page properties of the document.</param>
    /// <param name="baseline">The pagination of an earlier revision of the document for the same page geometry, or null to paginate everything.</param>
    internal FlowPaginationRun(FlowDocument document, Size actualSize, in FlowPageKey key, FlowPaginationBaseline? baseline = null)
    {
        _document = document;
        _baseline = baseline;
        Revision = document.Revision;
        ActualSize = actualSize;
        Key = key;
        ResolveGeometry();
    }

    /// <summary>Gets the revision of the document that the run paginates.</summary>
    internal long Revision { get; }

    /// <summary>Gets the size of the pages.</summary>
    internal Size ActualSize { get; }

    /// <summary>Gets the page properties of the document that the run paginates for.</summary>
    internal FlowPageKey Key { get; }

    /// <summary>Gets the margin of the pages.</summary>
    internal Thickness Margin { get; private set; }

    /// <summary>Gets the columns of a page.</summary>
    internal FlowColumnLayout Columns { get; private set; }

    /// <summary>Gets the height of the area of a page that holds columns.</summary>
    internal double ContentHeight { get; private set; }

    /// <summary>Gets the height of the document laid out in one column.</summary>
    internal double DocumentHeight { get; private set; }

    /// <summary>Gets the vertical places found for figures, or null when no figure needs one.</summary>
    internal FlowFigureHints? Hints { get; private set; }

    /// <summary>Gets a value indicating whether the document holds figures, which may reach past their column.</summary>
    internal bool HasFigures { get; private set; }

    /// <summary>Gets the editor that laid the document out, whose layout the columns of the pages show.</summary>
    internal RichTextBox? LayoutHost { get; private set; }

    /// <summary>Gets a value indicating whether the columns can show the layout of the editor, which is not so when embedded user interface elements need an editor of their own.</summary>
    internal bool SharesLayout { get; private set; }

    /// <summary>Gets the columns that the document was cut into, once the run is complete.</summary>
    internal List<FlowSlab> Slabs { get; private set; } = [];

    /// <summary>Gets the number of top level blocks at the start of the document that were not laid out again because the baseline holds their layout.</summary>
    internal int ReusedBlocks => _reusedBlocks;

    /// <summary>Gets the number of columns at the start of the document that were not planned again because the baseline holds them.</summary>
    internal int ReusedBands { get; private set; }

    /// <summary>Gets what a later pagination of this document can continue from, or null when the document cannot be continued from: it holds figures or embedded user interface elements.</summary>
    internal FlowPaginationBaseline? Result { get; private set; }

    /// <summary>Checks whether a document holds a user interface element inside its text.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether an inline container holds an element.</returns>
    internal static bool HasEmbeddedElements(FlowDocument document)
    {
        var segments = document.GetSegments();
        for (var index = 0; index < segments.Count; index++)
        {
            if (segments[index].Element is InlineUIContainer { Child: not null })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether the run was made for a document revision and page geometry.</summary>
    /// <param name="revision">The revision of the document.</param>
    /// <param name="actualSize">The size of the pages.</param>
    /// <param name="key">The page properties of the document.</param>
    /// <returns>Whether the results of the run are those of the revision and geometry.</returns>
    internal bool Matches(long revision, Size actualSize, in FlowPageKey key) => Revision == revision && ActualSize == actualSize && Key == key;

    /// <summary>Gets the page that the editors of the columns lay the document out for.</summary>
    /// <returns>The page.</returns>
    internal FlowPageContext GetPageContext() =>
        new(ActualSize.Width, ActualSize.Height, Margin, Columns.Count, Columns.ColumnWidth, Columns.Gap) { Hints = Hints };

    /// <summary>Does work until a time has passed or the run is complete.</summary>
    /// <param name="deadline">The timestamp after which no further piece of work is started.</param>
    /// <returns>Whether work remains.</returns>
    internal bool Step(long deadline)
    {
        while (_phase != PhaseDone)
        {
            if (!RunCurrentPhase(deadline))
            {
                return true;
            }

            if (_phase != PhaseDone && Stopwatch.GetTimestamp() >= deadline)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Does the work of the current phase.</summary>
    /// <param name="deadline">The timestamp after which no further block is laid out.</param>
    /// <returns>Whether the phase is complete; false when it has to be called again.</returns>
    private bool RunCurrentPhase(long deadline)
    {
        if (_phase == PhaseStart)
        {
            _phase = _document.PlainText.Length > 0 ? PhaseBeginLayout : PhaseDone;
            return true;
        }

        if (_phase == PhaseBeginLayout)
        {
            BeginLayout();
            return true;
        }

        if (_phase == PhaseLayout)
        {
            if (_layout!.Step(deadline))
            {
                return false;
            }

            _phase = PhaseEndLayout;
            return true;
        }

        EndLayout();
        return true;
    }

    /// <summary>Resolves the margin of the pages and their columns.</summary>
    private void ResolveGeometry()
    {
        var margin = _document.ComputePageMargin();
        var width = Math.Max(1, ActualSize.Width - margin.Left - margin.Right);
        var adjustment = FlowColumnLayout.GetMarginAdjustment(_document, width);
        if (adjustment > 0)
        {
            margin = new(margin.Left, margin.Top, margin.Right + adjustment - (adjustment / MarginAdjustmentDrift), margin.Bottom);
            width = Math.Max(1, ActualSize.Width - margin.Left - margin.Right);
        }

        Margin = margin;
        ContentHeight = Math.Max(1, ActualSize.Height - margin.Top - margin.Bottom);
        Columns = FlowColumnLayout.Resolve(_document, width);
    }

    /// <summary>Creates the editor with the copy of the document unless an earlier pass made it, and lays it out in the width of one column with the figure places found so far.</summary>
    private void BeginLayout()
    {
        // A layout that repeats for figures lays out the copy again with other hints; the copy is not made again.
        _host ??= FlowDocumentPaginator.CreateDocumentHost(_document);
        _host.PageContext = GetPageContext();
        _layout = _host.BeginIncrementalLayout(Columns.ColumnWidth, _baseline?.Host);
        _reusedBlocks = _layout.ReusedBlocks;
        _phase = PhaseLayout;
    }

    /// <summary>Takes the finished layout, cuts it into columns and decides whether the figures need another layout.</summary>
    private void EndLayout()
    {
        var width = Columns.ColumnWidth;
        var host = _host!;
        _ = _layout!.Complete();
        var model = host.BuildPaginationModel(width);
        var measuredHeight = 0.0;
        var embedded = model.HasEmbeddedElements || HasEmbeddedElements(_document);
        if (embedded)
        {
            host.Measure(new(width, double.PositiveInfinity));
            host.Arrange(new(0, 0, width, Math.Max(1, host.DesiredSize.Height)));
            measuredHeight = host.DesiredSize.Height;
            model = host.BuildPaginationModel(width);
        }

        DocumentHeight = Math.Max(1, Math.Max(model.Height, measuredHeight));
        HasFigures = model.Figures.Count > 0;
        LayoutHost = host;
        SharesLayout = !embedded;
        var slabs = Plan(model, out var trace);
        if (_figurePass < MaxFigurePasses && model.Figures.Count > 0 && RepeatForFigures(model.Figures, slabs))
        {
            return;
        }

        Slabs = slabs;
        Result = !embedded && model.Figures.Count == 0 && Hints is null && model.BlockUnitStarts is { } starts ? new(host, trace, starts) : null;
        _host = null;
        _layout = null;
        _phase = PhaseDone;
    }

    /// <summary>Cuts the layout into columns, continuing from the columns of the baseline that cannot have changed.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="trace">Receives what a later pagination needs to continue from this one.</param>
    /// <returns>The columns.</returns>
    private List<FlowSlab> Plan(FlowPaginationModel model, out FlowPaginationPlanner.Trace trace)
    {
        var earlier = _baseline;
        if (earlier is null || _reusedBlocks <= 0 || _figurePass != 0 || model.BlockUnitStarts is not { } starts || _reusedBlocks >= starts.Length || _reusedBlocks >= earlier.BlockUnitStarts.Length
            || starts[_reusedBlocks] != earlier.BlockUnitStarts[_reusedBlocks])
        {
            return FlowPaginationPlanner.Plan(model, ContentHeight, null, 0, out trace);
        }

        var slabs = FlowPaginationPlanner.Plan(model, ContentHeight, earlier.Trace, starts[_reusedBlocks], out trace);
        ReusedBands = trace.ReusedBands;
        return slabs;
    }

    /// <summary>Starts another layout when the figures want other places than the layout gave them.</summary>
    /// <param name="figures">The figures of the layout.</param>
    /// <param name="slabs">The columns the layout was cut into.</param>
    /// <returns>Whether the layout is laid out again; false when the layout stays.</returns>
    private bool RepeatForFigures(List<FlowFigureInfo> figures, List<FlowSlab> slabs)
    {
        var next = FlowFigurePlacement.ComputeHints(figures, slabs, GetPageContext());
        if (next.IsSameAs(Hints))
        {
            return false;
        }

        // Moving a figure can move its own anchor line to the other place and back. The layout then alternates
        // between two sets of hints, so it settles on the set with fewer places that the figures are moved to.
        var alternates = _figurePass > 0 && next.IsSameAs(_earlierHints);
        if (alternates && KeepsFewerPlaces())
        {
            return false;
        }

        Restart(alternates ? _earlierHints : next, alternates);
        return true;
    }

    /// <summary>Checks whether the hints of the current layout hold no more places than the hints of the layout before it.</summary>
    /// <returns>Whether the current hints are the simpler ones.</returns>
    private bool KeepsFewerPlaces() => (Hints?.Size ?? 0) <= (_earlierHints?.Size ?? 0);

    /// <summary>Lays the document out again with other hints.</summary>
    /// <param name="target">The hints for the next layout.</param>
    /// <param name="settled">Whether the hints are the final ones, so that the layout is not checked again.</param>
    private void Restart(FlowFigureHints? target, bool settled)
    {
        // A copy whose user interface stand-ins were measured keeps that measurement, so the next pass starts with a fresh copy.
        if (!SharesLayout)
        {
            _host = null;
        }

        _earlierHints = Hints;
        _baseline = null;
        _reusedBlocks = 0;
        ReusedBands = 0;
        Hints = target;
        _figurePass = settled ? MaxFigurePasses : _figurePass + 1;
        _phase = PhaseBeginLayout;
    }
}

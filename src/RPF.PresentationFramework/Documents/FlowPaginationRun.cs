// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Documents;

/// <summary>
/// One pagination of a document for one page geometry: it lays the document out once (once more for each pass that moves figures), cuts the layout into columns,
/// and can do so in slices of time so that a long document does not block the dispatcher.
/// </summary>
internal sealed class FlowPaginationRun
{
    /// <summary>The phase in which nothing was done yet.</summary>
    private const int PhaseStart = 0;

    /// <summary>The phase in which the document is copied, unless an earlier pass made an editor.</summary>
    private const int PhaseCopy = 1;

    /// <summary>The phase in which the editor that holds the copy is created, which refreshes the inherited values of the whole copy.</summary>
    private const int PhaseCreateHost = 2;

    /// <summary>The phase in which the layout starts: the blocks that an earlier layout holds are taken over.</summary>
    private const int PhaseBeginLayout = 3;

    /// <summary>The phase in which the blocks of the document are laid out in slices.</summary>
    private const int PhaseLayout = 4;

    /// <summary>The phase in which the finished layout is handed to the editor.</summary>
    private const int PhaseCompleteLayout = 5;

    /// <summary>The phase in which the finished layout is described to the planner.</summary>
    private const int PhaseModel = 6;

    /// <summary>The phase in which the layout is cut into columns.</summary>
    private const int PhasePlan = 7;

    /// <summary>The phase in which the places of figures and the cuts of floaters are checked, and the layout is repeated when they changed.</summary>
    private const int PhaseHints = 8;

    /// <summary>The phase in which everything is done.</summary>
    private const int PhaseDone = 9;

    /// <summary>The phase in which the layout of an earlier pagination of the same document is cut again for other pages, with no layout of its own.</summary>
    private const int PhaseReplan = 10;

    /// <summary>The share of the width that a page margin adjustment gives back to avoid a column that is one pixel too narrow (FlowDocumentPage.FormatFinite).</summary>
    private const double MarginAdjustmentDrift = 100;

    /// <summary>The number of times the layout is repeated at most to find the vertical place of figures.</summary>
    private const int MaxFigurePasses = 3;

    /// <summary>The number of times the layout is repeated at most to find where floaters are cut; when the cuts have not settled by then, floaters are not formatted again per column.</summary>
    private const int MaxFloaterPasses = 3;

    /// <summary>The tolerance for the coordinates of cuts.</summary>
    private const double CutTolerance = 0.01;

    /// <summary>Stores the document that is paginated.</summary>
    private readonly FlowDocument _document;

    /// <summary>Stores whether the document did not change since the pagination of the baseline, and only the pages are another size.</summary>
    private readonly bool _unchanged;

    /// <summary>Stores whether the plan of the baseline cuts columns of the height that this run cuts.</summary>
    private readonly bool _sharesPlan;

    /// <summary>Stores what the paginator is told before the copy of the baseline changes, or null when the run never keeps the copy of the baseline.</summary>
    private readonly Action? _beforeKeptChange;

    /// <summary>Stores what the run does next.</summary>
    private int _phase;

    /// <summary>Stores the number of times the layout was repeated for figures.</summary>
    private int _figurePass;

    /// <summary>Stores the number of times the layout was repeated for the cuts of floaters.</summary>
    private int _floaterPass;

    /// <summary>Stores the zero based number of the layout that is built, which is the number of times a layout was started again.</summary>
    private int _passIndex;

    /// <summary>Stores whether floaters are laid out in one piece because the cuts did not settle.</summary>
    private bool _forbidBreaks;

    /// <summary>Stores the number of top level blocks that the next layout takes from the layout before it, or a negative number when it starts from the baseline.</summary>
    private int _restartBlock = -1;

    /// <summary>Stores the hints of the layout before the current one, which tells a layout that alternates between two sets of hints.</summary>
    private FlowFigureHints? _earlierHints;

    /// <summary>Stores the copy of the document that the next phase puts into an editor.</summary>
    private FlowDocument? _copy;

    /// <summary>Detached section and list descendants in a sliced copy.</summary>
    private FlowDocument.PaginationCopy? _copyCursor;

    /// <summary>Stores the editor that holds the document being laid out.</summary>
    private RichTextBox? _host;

    /// <summary>Stores the layout that is being built in slices.</summary>
    private RichTextBox.IncrementalLayout? _layout;

    /// <summary>Stores the pagination of an earlier revision of the document that the blocks at the start of the document that did not change are taken from, or null.</summary>
    private FlowPaginationBaseline? _baseline;

    /// <summary>Stores the number of top level blocks that the layout took from the baseline.</summary>
    private int _reusedBlocks;

    /// <summary>Stores the editor of the baseline whose copy of the document this run brought up to date, or null when the run copied the document.</summary>
    private RichTextBox? _keptHost;

    /// <summary>Stores the layout that the editor of the baseline held before its copy was brought up to date, whose blocks at the start the layout of the run takes as they are.</summary>
    private RichTextBox.KeptLayout? _keptEarlier;

    /// <summary>Stores the number of top level blocks at the start of the kept copy that stayed as they are.</summary>
    private int _keptBlocks = -1;

    /// <summary>Stores the number of top level blocks at the end of the kept copy that stayed as they are.</summary>
    private int _keptTail;

    /// <summary>Stores the layouts that the passes of this run kept, in the order of the passes.</summary>
    private List<RichTextBox.KeptLayout?>? _keptLayouts;

    /// <summary>Stores the descriptions of the layouts of the passes of this run, in the order of the passes.</summary>
    private List<FlowPaginationModel?>? _keptModels;

    /// <summary>Stores the cuts of floaters that the plan of the first pass made, which a later pagination adds for the columns that it takes from this one.</summary>
    private List<FlowFloaterBreak>? _firstCuts;

    /// <summary>Stores what a later pagination needs to continue from the plan of the first pass, once that pass planned.</summary>
    private FlowPaginationPlanner.Trace? _firstTrace;

    /// <summary>Stores where the units of each top level block start in the first pass, once that pass described its layout.</summary>
    private int[]? _firstStarts;

    /// <summary>Stores what the finished layout looks like to the planner, from the phase that describes it until the phase that checks the figures.</summary>
    private FlowPaginationModel? _model;

    /// <summary>The unfinished glyph, block or unit pass for the current layout.</summary>
    private RichTextBox.IPaginationDescription? _description;

    /// <summary>The measured height while describing the second layout of embedded children.</summary>
    private double? _measuredHeight;

    /// <summary>Stores whether the document holds user interface elements inside its text, which the phase that describes the layout found.</summary>
    private bool _embedded;

    /// <summary>Stores the unpublished state of a suspended column pass.</summary>
    private FlowPaginationPlanner.ColumnPlan? _columnPlan;

    /// <summary>Stores the columns that the plan cut the layout into, until the phase that checks the figures.</summary>
    private List<FlowSlab>? _planned;

    /// <summary>Stores what a later pagination needs to continue from the plan, until the phase that checks the figures.</summary>
    private FlowPaginationPlanner.Trace? _trace;

    /// <summary>Stores where the plan cut floaters, or null when floaters are cut as one box, until the phase that checks the figures.</summary>
    private List<FlowFloaterBreak>? _cuts;

    /// <summary>Initializes a new instance of the <see cref="FlowPaginationRun"/> class.</summary>
    /// <param name="document">The document to paginate.</param>
    /// <param name="actualSize">The size of the pages after the page properties of the document were applied.</param>
    /// <param name="key">The page properties of the document.</param>
    /// <param name="baseline">The pagination of an earlier revision of the document whose page properties give the layout the same inputs, or null to paginate everything.</param>
    /// <param name="unchanged">Whether the document is the one that the baseline paginated and only the size of the pages differs.</param>
    /// <param name="beforeKeptChange">What the paginator does before the copy of the baseline changes, or null to copy the document always.</param>
    internal FlowPaginationRun(FlowDocument document, Size actualSize, in FlowPageKey key, FlowPaginationBaseline? baseline = null, bool unchanged = false, Action? beforeKeptChange = null)
    {
        _document = document;
        _beforeKeptChange = beforeKeptChange;
        _baseline = baseline;
        Revision = document.Revision;
        ActualSize = actualSize;
        Key = key;
        ResolveGeometry();
        _unchanged = unchanged;
        if (baseline is not null)
        {
            // Every pagination starts without hints, as a full pagination does, so the plan of the first pass cuts the same columns when they are as high.
            _sharesPlan = BitConverter.DoubleToInt64Bits(baseline.Page.ContentHeight) == BitConverter.DoubleToInt64Bits(ContentHeight);
        }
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

    /// <summary>Gets the vertical places found for figures and the cuts found for floaters, or null when neither needs one.</summary>
    internal FlowFigureHints? Hints { get; private set; }

    /// <summary>Gets the figures of the final layout, including their clipped text ranges.</summary>
    internal List<FlowFigureInfo>? Figures { get; private set; }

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

    /// <summary>Checks whether a document holds a floater or figure.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether a block is anchored in the text.</returns>
    internal static bool HasAnchoredBlocks(FlowDocument document)
    {
        var segments = document.GetSegments();
        for (var index = 0; index < segments.Count; index++)
        {
            if (segments[index].Element is AnchoredBlock)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a document has text, which is whether its text is not empty, without building the text of the whole document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether a segment of a top level block has text; the blocks are looked at in order until one has.</returns>
    internal static bool HasText(FlowDocument document)
    {
        var blocks = document.Blocks;
        for (var index = 0; index < blocks.Count; index++)
        {
            var segments = document.GetSegments(index, 1, 0);
            for (var segment = 0; segment < segments.Count; segment++)
            {
                if (segments[segment].Text.Length != 0)
                {
                    return true;
                }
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
        new(ActualSize.Width, ActualSize.Height, Margin, Columns.Count, Columns.ColumnWidth, Columns.Gap) { Hints = Hints, IsPaged = true };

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

    /// <summary>Adds the cuts of floaters that the baseline made in the columns that the plan took from it, which the plan did not make again.</summary>
    /// <param name="earlier">The baseline.</param>
    /// <param name="slabs">The columns.</param>
    /// <param name="reused">The number of columns at the start that were taken from the baseline.</param>
    /// <param name="cuts">Receives the cuts, or is null when floaters are cut as one box.</param>
    private static void KeepEarlierCuts(FlowPaginationBaseline earlier, List<FlowSlab> slabs, int reused, List<FlowFloaterBreak>? cuts)
    {
        if (cuts is null || earlier.FirstCuts is not { } earlierCuts)
        {
            return;
        }

        var top = reused < slabs.Count ? slabs[reused].Top : double.PositiveInfinity;
        for (var index = 0; index < earlierCuts.Count; index++)
        {
            var cut = earlierCuts[index];
            if (cut.At <= top + CutTolerance)
            {
                cuts.Add(cut);
            }
        }
    }

    /// <summary>Does the work of the current phase.</summary>
    /// <param name="deadline">The timestamp after which no further block is laid out.</param>
    /// <returns>Whether the phase is complete; false when it has to be called again.</returns>
    private bool RunCurrentPhase(long deadline)
    {
        return _phase switch
        {
            PhaseStart => StartRun(),
            PhaseCopy => CopyDocument(deadline),
            PhaseCreateHost => CreateHost(),
            PhaseBeginLayout => BeginLayout(),
            PhaseLayout => StepLayout(deadline),
            PhaseCompleteLayout => CompleteLayout(),
            PhaseModel => DescribeLayout(deadline),
            PhasePlan => PlanColumns(deadline),
            PhaseReplan => Replan(),
            _ => CheckHints(),
        };
    }

    /// <summary>Decides whether the document has text that needs a layout, and whether the layout of the baseline is the layout of the document.</summary>
    /// <returns>Always true: the phase is complete.</returns>
    private bool StartRun()
    {
        if (!HasText(_document))
        {
            _phase = PhaseDone;
        }
        else
        {
            _phase = CanReplan() ? PhaseReplan : PhaseCopy;
        }

        return true;
    }

    /// <summary>Checks whether the layout of the baseline is the layout of the document at the width of the columns now, so that only the plan has to be made again.</summary>
    /// <returns>Whether the document did not change, the columns are as wide as they were, nothing is anchored whose place the page decides, and the editor still holds its layout.</returns>
    private bool CanReplan() =>
        _unchanged && _baseline is { Passes: null } baseline
        && BitConverter.DoubleToInt64Bits(baseline.Page.ColumnWidth) == BitConverter.DoubleToInt64Bits(Columns.ColumnWidth)
        && !HasAnchoredBlocks(_document) && baseline.Host.IsKeptLayoutCurrent(Columns.ColumnWidth) && baseline.Host.AreKeptElementsCurrent();

    /// <summary>Takes the editor and the layout of the baseline for the document, which is the same: the plan cuts it again for the pages.</summary>
    /// <returns>Always true: the phase is complete.</returns>
    private bool Replan()
    {
        _host = _baseline!.Host;
        _host.PageContext = GetPageContext();
        _host.RefreshKeptPage();
        _reusedBlocks = _baseline.BlockCount;
        _phase = PhaseModel;
        return true;
    }

    /// <summary>Lays out the next blocks of the copy of the document until the deadline.</summary>
    /// <param name="deadline">The timestamp after which no further block is laid out.</param>
    /// <returns>Whether the phase is complete; false when it has to be called again.</returns>
    private bool StepLayout(long deadline)
    {
        if (_layout!.Step(deadline))
        {
            return false;
        }

        _phase = PhaseCompleteLayout;
        return true;
    }

    /// <summary>Finishes the layout of the copy of the document.</summary>
    /// <returns>Always true: the phase is complete.</returns>
    private bool CompleteLayout()
    {
        var handed = _layout!.Complete();
        (_keptLayouts ??= []).Add(handed ? _host!.GetKeptLayout() : null);
        _phase = PhaseModel;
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

    /// <summary>Copies the document unless an earlier pass made an editor, which a layout that repeats for figures or floaters lays out again with other hints.</summary>
    /// <param name="deadline">The timestamp at which copying yields.</param>
    /// <returns>Whether the document is ready for the host.</returns>
    private bool CopyDocument(long deadline)
    {
        if (_host is null)
        {
            if (_copy is null && TryKeepCopy())
            {
                _phase = PhaseBeginLayout;
                return true;
            }

            _copy ??= FlowDocumentPaginator.StartCopy(_document);
            if (!FlowDocumentPaginator.ContinueCopy(_document, _copy, deadline, ref _copyCursor))
            {
                return false;
            }
        }

        _phase = PhaseCreateHost;
        return true;
    }

    /// <summary>Brings the copy of the document that the editor of the baseline holds up to date, when the editor of the baseline laid out every pass and can keep its copy.</summary>
    /// <returns>Whether the editor of the baseline is the editor of the run now, with a copy of the document as it is.</returns>
    private bool TryKeepCopy()
    {
        if (_beforeKeptChange is null || _keptHost is not null || _passIndex != 0 || _baseline is not { } baseline || baseline.Host.Document is not { } copy)
        {
            return false;
        }

        // The layout that the editor holds is of the copy as it is now, so it is taken before the copy changes.
        // A pagination with figures continues every pass from the layout of the same pass, which are all layouts of the kept copy.
        var earlier = baseline.Passes is { Count: > 0 } passes ? passes[0] : baseline.Host.GetKeptLayout();
        if (earlier is null || !FlowDocumentPaginator.TryUpdateCopy(_document, copy, BeforeKeptChange, out var sameBlocks, out var tailBlocks))
        {
            return false;
        }

        _host = baseline.Host;
        _keptHost = _host;
        _keptEarlier = earlier;
        _keptBlocks = sameBlocks;
        _keptTail = tailBlocks;
        return true;
    }

    /// <summary>Tells the paginator that the copy of the baseline is about to change, and lets the editor forget the layout of the copy as it was.</summary>
    private void BeforeKeptChange()
    {
        _beforeKeptChange!();
        _baseline!.Host.ForgetKeptLayout();
    }

    /// <summary>Creates the editor that holds the copy of the document, unless an earlier pass made it.</summary>
    /// <returns>Always true: the phase is complete.</returns>
    private bool CreateHost()
    {
        if (_copy is { } copy)
        {
            _host = FlowDocumentPaginator.CreateHost(copy);
            _copy = null;
            _copyCursor = null;
        }

        _phase = PhaseBeginLayout;
        return true;
    }

    /// <summary>Starts to lay the copy of the document out in the width of one column with the hints found so far.</summary>
    /// <returns>Always true: the phase is complete.</returns>
    private bool BeginLayout()
    {
        _host!.PageContext = GetPageContext();
        if (_restartBlock >= 0)
        {
            // Only floaters were cut differently: the blocks before the first block that holds one of them stay as they are.
            _layout = _host.BeginIncrementalLayout(Columns.ColumnWidth, null, _restartBlock);
            _reusedBlocks = Math.Min(_reusedBlocks, _restartBlock);
        }
        else
        {
            _layout = IsKeptLayout()
                ? _host.BeginIncrementalLayoutFrom(Columns.ColumnWidth, GetEarlierLayout(), _keptBlocks, _passIndex == 0 ? _keptTail : 0)
                : _host.BeginIncrementalLayoutFrom(Columns.ColumnWidth, GetEarlierLayout());

            // The layout moves the blocks at the end of the kept layout into itself, so a later layout must not take them again.
            _keptTail = 0;
            _reusedBlocks = _passIndex == 0 ? _layout.ReusedBlocks : Math.Min(_reusedBlocks, _layout.ReusedBlocks);
        }

        _phase = PhaseLayout;
        return true;
    }

    /// <summary>Describes the finished layout to the planner.</summary>
    /// <param name="deadline">The timestamp after which the description yields.</param>
    /// <returns>Whether the layout is ready to plan.</returns>
    private bool DescribeLayout(long deadline)
    {
        var host = _host!;
        var width = Columns.ColumnWidth;
        var earlier = _measuredHeight.HasValue ? null : GetEarlierModel();
        var model = host.BuildPaginationModel(width, earlier, deadline, ref _description);
        if (model is null)
        {
            return false;
        }

        _description = null;
        if (!_measuredHeight.HasValue && model.HasEmbeddedElements)
        {
            host.Measure(new(width, double.PositiveInfinity));
            host.Arrange(new(0, 0, width, Math.Max(1, host.DesiredSize.Height)));
            _measuredHeight = host.DesiredSize.Height;
            return true;
        }

        var embedded = _measuredHeight.HasValue;
        DocumentHeight = Math.Max(1, Math.Max(model.Height, _measuredHeight.GetValueOrDefault()));
        Figures = model.Figures.Count > 0 ? model.Figures : null;
        _measuredHeight = null;
        _model = model;
        (_keptModels ??= []).Add(_model);
        if (_passIndex == 0)
        {
            _firstStarts = _model.BlockUnitStarts;
        }

        _embedded = embedded;
        LayoutHost = _host;
        SharesLayout = !embedded;
        _phase = PhasePlan;
        return true;
    }

    /// <summary>Cuts the described layout into columns.</summary>
    /// <param name="deadline">The timestamp at which the plan yields.</param>
    /// <returns>Whether every column has been planned.</returns>
    private bool PlanColumns(long deadline)
    {
        if (_columnPlan is null)
        {
            _cuts = _forbidBreaks || _embedded ? null : new List<FlowFloaterBreak>();
            var earlierTrace = CanResumePlan(_model!, out var earlier, out var sharedUnits) ? earlier.Trace : null;
            _columnPlan = new(_model!, ContentHeight, earlierTrace, sharedUnits, _cuts, Hints);
        }

        if (!_columnPlan.Advance(deadline))
        {
            return false;
        }

        _planned = _columnPlan.Slabs;
        var trace = _columnPlan.Result;
        _columnPlan = null;
        _trace = trace;
        if (_passIndex == 0)
        {
            ReusedBands = trace.ReusedBands;
            if (ReusedBands > 0)
            {
                KeepEarlierCuts(_baseline!, _planned, ReusedBands, _cuts);
            }

            _firstTrace = trace;
            _firstCuts = _cuts;
        }

        _phase = PhaseHints;
        return true;
    }

    /// <summary>Decides whether the figures and floaters need another layout, and completes the run when they do not.</summary>
    /// <returns>Always true: the phase is complete.</returns>
    private bool CheckHints()
    {
        var model = _model!;
        var slabs = _planned!;
        var cuts = _cuts;
        if (RepeatForHints(model, slabs, cuts))
        {
            ReleasePlan();
            return true;
        }

        Slabs = slabs;
        Result = CreateResult(model);
        _host!.ReleaseBlockMatch();
        ReleasePlan();
        _host = null;
        _layout = null;
        _phase = PhaseDone;
        return true;
    }

    /// <summary>Lets go of what the phases between the layout and the check of the figures hand on.</summary>
    private void ReleasePlan()
    {
        _model = null;
        _planned = null;
        _trace = null;
        _cuts = null;
    }

    /// <summary>Gets the phase that starts a layout again: the editor of the pass before is used again unless the pass left it with measured stand-ins.</summary>
    /// <returns>The phase.</returns>
    private int GetRestartPhase() => _host is null ? PhaseCopy : PhaseBeginLayout;

    /// <summary>Checks whether the layout that starts is one of the editor whose copy was kept, which continues from the layout of the same pass before the copy changed.</summary>
    /// <returns>Whether the editor is the one of the baseline.</returns>
    private bool IsKeptLayout() => _keptHost is not null && ReferenceEquals(_host, _keptHost) && _restartBlock < 0;

    /// <summary>Gets the layout of the baseline that the layout of the current pass continues from.</summary>
    /// <returns>The kept layout of the pass with the same number, or of the editor when one pass laid the document out; null when there is none.</returns>
    private RichTextBox.KeptLayout? GetEarlierLayout()
    {
        if (IsKeptLayout() && _passIndex == 0)
        {
            return _keptEarlier;
        }

        if (_baseline is not { } baseline)
        {
            return null;
        }

        if (baseline.Passes is { } passes)
        {
            return _passIndex < passes.Count ? passes[_passIndex] : null;
        }

        return _passIndex == 0 ? baseline.Host.GetKeptLayout() : null;
    }

    /// <summary>Gets the description of the layout of the baseline that the layout of the current pass continued from.</summary>
    /// <returns>The description of the pass with the same number, or null when the pass continued from the layout of the pass before it or the baseline kept no description.</returns>
    private FlowPaginationModel? GetEarlierModel() =>
        _restartBlock < 0 && _baseline?.Models is { } models && _passIndex < models.Count ? models[_passIndex] : null;

    /// <summary>Gets what a later pagination of the document can continue from.</summary>
    /// <param name="model">The laid out document of the last pass.</param>
    /// <returns>The baseline, or null when the document cannot be continued from: it holds embedded user interface elements, or a pass kept no layout.</returns>
    private FlowPaginationBaseline? CreateResult(FlowPaginationModel model)
    {
        if (_embedded || model.BlockUnitStarts is not { } starts)
        {
            return null;
        }

        var page = GetPageContext() with { Hints = null };
        if (_passIndex > 0)
        {
            return CreatePassResult(in page);
        }

        // An editor that holds no layout, because the document changed while the layout was built, cannot be continued from.
        return _host!.GetKeptLayout() is not null ? new(_host, _trace!, starts, _firstCuts) { Page = page, Models = _keptModels } : null;
    }

    /// <summary>Gets what a later pagination of a document that was laid out more than once, for figures or for the cuts of floaters, can continue from.</summary>
    /// <param name="page">The page of the passes.</param>
    /// <returns>The baseline, or null when a pass kept no layout.</returns>
    private FlowPaginationBaseline? CreatePassResult(in FlowPageContext page)
    {
        // Every pass lays the document out with other hints, so a later pagination continues each pass from the layout of the same pass. The plan that it
        // continues from is the one of the first pass, which started without hints just as the first pass of a later pagination does.
        if (_firstTrace is not { } trace || _firstStarts is not { } firstStarts || _keptLayouts is not { } kept)
        {
            return null;
        }

        return kept.Count == _passIndex + 1 && !kept.Contains(null) ? new(_host!, trace, firstStarts, _firstCuts) { Page = page, Passes = kept, Models = _keptModels } : null;
    }

    /// <summary>Checks whether the plan can continue from the columns of the baseline.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="earlier">Receives the baseline.</param>
    /// <param name="sharedUnits">Receives the number of units at the start that are those of the baseline.</param>
    /// <returns>Whether the shared blocks contain all figures and end at the same unit in both revisions.</returns>
    private bool CanResumePlan(FlowPaginationModel model, [NotNullWhen(true)] out FlowPaginationBaseline? earlier, out int sharedUnits)
    {
        earlier = _baseline;
        sharedUnits = 0;
        if (earlier is null || !SharesPlan() || model.BlockUnitStarts is not { } starts)
        {
            return false;
        }

        if (_reusedBlocks >= starts.Length || _reusedBlocks >= earlier.BlockUnitStarts.Length || starts[_reusedBlocks] != earlier.BlockUnitStarts[_reusedBlocks]
            || !SharesFigures(model, earlier))
        {
            return false;
        }

        sharedUnits = starts[_reusedBlocks];
        return true;
    }

    /// <summary>Checks both revisions because removing the last figure can also affect preceding columns.</summary>
    /// <param name="model">The new first pass.</param>
    /// <param name="earlier">The baseline whose first pass supplied the prefix.</param>
    /// <returns>Whether every figure belongs to the reused blocks in both revisions.</returns>
    private bool SharesFigures(FlowPaginationModel model, FlowPaginationBaseline earlier)
    {
        // A later model can take over the figure list. The original per-block offsets still describe the baseline.
        if (earlier.Models is not { Count: > 0 } models || models[0]?.BlockFigureStarts is not { } previous)
        {
            return false;
        }

        var count = model.Figures.Count;
        return previous[^1] == count && (count == 0 ||
            (model.BlockFigureStarts is { } current && current[_reusedBlocks] == count && previous[_reusedBlocks] == count));
    }

    /// <summary>Checks whether the units of the first pass can be those of the baseline.</summary>
    /// <returns>Whether the first pass, which like the first pass of the baseline has no hints, took blocks of the baseline for columns of the same height.</returns>
    private bool SharesPlan() => _sharesPlan && Hints is null && _reusedBlocks > 0 && _passIndex == 0;

    /// <summary>Starts another layout when the figures want other places or the floaters other cuts than the layout gave them.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="slabs">The columns the layout was cut into.</param>
    /// <param name="cuts">The cuts the plan made, or null when floaters are cut as one box.</param>
    /// <returns>Whether the layout is laid out again; false when the layout stays.</returns>
    private bool RepeatForHints(FlowPaginationModel model, List<FlowSlab> slabs, List<FlowFloaterBreak>? cuts)
    {
        var placesFigures = _figurePass < MaxFigurePasses && model.Figures.Count > 0;
        var cutsFloaters = HasCuts(cuts);
        if (!placesFigures && !cutsFloaters)
        {
            return false;
        }

        var next = ComputeHints(model, slabs, placesFigures);
        FlowFloaterCuts.AddBreaks(next, cutsFloaters ? cuts : null);

        if (next.IsSameAs(Hints))
        {
            return false;
        }

        return next.AreFiguresSameAs(Hints) ? RepeatForFloaters(next, model) : RepeatForFigures(next);
    }

    /// <summary>Checks whether the floaters are cut in the layout or were cut in the layout before.</summary>
    /// <param name="cuts">The cuts the plan made, or null when floaters are cut as one box.</param>
    /// <returns>Whether the plan made a cut or the hints of the layout hold one.</returns>
    private bool HasCuts(List<FlowFloaterBreak>? cuts) => cuts is not null && (Hints?.BreakCount > 0 || cuts.Count > 0);

    /// <summary>Computes the places of the figures for the next layout.</summary>
    /// <param name="model">The laid out document.</param>
    /// <param name="slabs">The columns the layout was cut into.</param>
    /// <param name="placesFigures">Whether the figures are placed again; otherwise the places of the current hints stay.</param>
    /// <returns>The new hints, which hold no cut of a floater yet.</returns>
    private FlowFigureHints ComputeHints(FlowPaginationModel model, List<FlowSlab> slabs, bool placesFigures)
    {
        if (placesFigures)
        {
            return FlowFigurePlacement.ComputeHints(model.Figures, slabs, GetPageContext(), Hints);
        }

        FlowFigureHints next = new();
        Hints?.CopyFiguresTo(next);
        return next;
    }

    /// <summary>Starts another layout because the figures want other places.</summary>
    /// <param name="next">The hints for the next layout.</param>
    /// <returns>Whether the layout is laid out again; false when the layout stays.</returns>
    private bool RepeatForFigures(FlowFigureHints next)
    {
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

    /// <summary>Starts another layout because floaters are to be cut elsewhere; the blocks before the first block that holds a floater with other cuts are kept.</summary>
    /// <param name="next">The hints for the next layout, whose figures are those of the current hints.</param>
    /// <param name="model">The laid out document.</param>
    /// <returns>Whether the layout is laid out again.</returns>
    private bool RepeatForFloaters(FlowFigureHints next, FlowPaginationModel model)
    {
        if (!SharesLayout)
        {
            return false;
        }

        var target = next;
        if (_floaterPass >= MaxFloaterPasses)
        {
            // The cuts do not settle: the floaters are laid out in one piece and the planner cuts them as it did before floaters were formatted again.
            _forbidBreaks = true;
            target = new();
            Hints?.CopyFiguresTo(target);
        }

        var restart = FlowFloaterCuts.FindRestartBlock(target, Hints, model);
        if (restart == int.MaxValue && !_forbidBreaks)
        {
            // Only cuts of floaters that this layout does not hold differ, so the layout stays as it is.
            Hints = target;
            return false;
        }

        restart = restart == int.MaxValue ? 0 : restart;
        _floaterPass++;
        _passIndex++;
        _earlierHints = Hints;
        ReusedBands = 0;
        Hints = target;

        // The pass with the same number of the baseline was laid out with the hints that a full pagination has in this pass, and it can be taken up to the
        // first block that changed, which lies after the first floater with other cuts when the edit is after it.
        _restartBlock = HasEarlierPass() && restart < _reusedBlocks ? -1 : restart;
        _phase = GetRestartPhase();
        return true;
    }

    /// <summary>Checks whether the baseline kept a layout of the pass that starts.</summary>
    /// <returns>Whether the baseline kept the layouts of its passes and one with the number of the pass.</returns>
    private bool HasEarlierPass() => _baseline?.Passes is { } passes && _passIndex < passes.Count && passes[_passIndex] is not null;

    /// <summary>Checks whether the current hints hold no more places than the hints of the layout before it.</summary>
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
        _passIndex++;
        ReusedBands = 0;
        _restartBlock = -1;
        Hints = target;
        _figurePass = settled ? MaxFigurePasses : _figurePass + 1;
        _phase = GetRestartPhase();
    }
}

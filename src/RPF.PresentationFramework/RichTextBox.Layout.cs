// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Text;
using TextEffectSnapshot = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;

namespace System.Windows.Controls;

/// <summary>Provides RichTextBox.</summary>
public partial class RichTextBox
{
    /// <summary>Stores the latest reusable document geometry.</summary>
    private RichLayout? _cachedLayout;

    /// <summary>Stores the document that produced the reusable geometry.</summary>
    private Documents.FlowDocument? _cachedLayoutDocument;

    /// <summary>Stores the measurement service that produced the reusable geometry.</summary>
    private ITextMeasurer? _cachedLayoutMeasurer;

    /// <summary>Stores the inputs captured before building reusable geometry.</summary>
    private RichLayoutKey _cachedLayoutKey;

    /// <summary>Stores the page context of the reusable geometry.</summary>
    private Documents.FlowPageContext? _cachedLayoutPage;

    /// <summary>Stores the measured state of hosted inline visuals.</summary>
    private List<RichInlineMeasureState>? _cachedInlineMeasureStates;

    /// <summary>Identifies the newest document layout invocation.</summary>
    private ulong _richLayoutInvocation;

    /// <summary>Stores the layout invocation that the retained geometry was kept at, which any invalidation or newer layout moves past.</summary>
    private ulong _cachedLayoutInvocation;

    /// <summary>Stores whether the retained geometry was built while the measure of the text box was invalid, so that the measure that is due can use it.</summary>
    private bool _cachedLayoutBuiltBeforeMeasure;

    /// <summary>Stores whether a measure of the text box already used the retained geometry.</summary>
    private bool _cachedLayoutMeasured;

    /// <summary>Stores the layout that an incremental layout handed over, which the next layout request for the same inputs takes instead of laying the document out.</summary>
    private AdoptedLayout? _adoptedLayout;

    /// <summary>Retains the properties needed by layout and interaction without storing each glyph's substring.</summary>
    private enum GlyphTextKind
    {
        /// <summary>A glyph without text, such as a projected block separator.</summary>
        Empty,

        /// <summary>A glyph containing at least one non-whitespace character.</summary>
        Text,

        /// <summary>A glyph containing only spacing other than an explicit line break.</summary>
        Whitespace,

        /// <summary>An explicit carriage return, line feed or carriage return followed by a line feed.</summary>
        LineBreak,
    }

    /// <summary>Records the measured size of the user interface elements that block containers hold.</summary>
    /// <param name="box">The block box.</param>
    /// <param name="states">The recorded sizes.</param>
    private static void AddBlockMeasureStates(Documents.FlowBlockBox? box, ref List<RichInlineMeasureState>? states)
    {
        if (box is null)
        {
            return;
        }

        if (box.Child is { } child)
        {
            states ??= [];
            states.Add(new(child, box.ChildSize, child is Documents.FlowMeasureProxy ? new Size(box.ChildAvailableWidth, double.PositiveInfinity) : null));
        }

        foreach (var inner in box.Children)
        {
            AddBlockMeasureStates(inner, ref states);
        }
    }

    /// <summary>Checks whether a detached host's local values are published without expression evaluation.</summary>
    /// <param name="owner">The editor or its document.</param>
    /// <returns>Whether its local inputs can be checked by publication version.</returns>
    private static bool HasPublishedLocalInputs(DependencyObject owner)
    {
        if (!owner.TryGetStoredLocalValues(out var values, null))
        {
            return false;
        }

        if (values is not null)
        {
            foreach (var assignment in values)
            {
                if (assignment.Value is Expression)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Captures the inputs that decide the layout of a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="width">The available width.</param>
    /// <returns>The inputs.</returns>
    private RichLayoutKey CaptureLayoutKey(Documents.FlowDocument document, double width)
    {
        var pixelsPerDip = GetHostPixelsPerDip();
        return new(
            ResourceDictionary.GetVersion(),
            document.LayoutGeneration,
            BitConverter.DoubleToInt64Bits(width),
            BitConverter.DoubleToInt64Bits(pixelsPerDip),
            document.FlowDirection,
            new(document.FontFamily, BitConverter.DoubleToInt64Bits(document.FontSize), document.FontWeight, document.FontStyle, document.FontStretch),
            CaptureTextOptions(document, pixelsPerDip));
    }

    /// <summary>Provides BuildLayout.</summary>
    /// <param name = "width">The width value.</param>
    /// <returns>The operation result.</returns>
    private RichLayout BuildLayout(double width)
    {
        for (var pass = 0; pass < ScrollResolutionPasses; pass++)
        {
            var document = Document;
            var measurer = TextServices.Measurer;
            if (_cachedLayout is { } shared && CanReuseDetachedSourceLayout(document, measurer, width))
            {
                return shared;
            }

            var key = CaptureLayoutKey(document, width);
            if (_cachedLayout is { } cached && CanReuseLayout(document, measurer, key))
            {
                return cached;
            }

            if (TakeAdoptedLayout(document, measurer, key) is { } adopted)
            {
                return adopted;
            }

            if (BuildLayoutOnCacheMiss(document, measurer, key, width) is { } layout)
            {
                return layout;
            }
        }

        throw new InvalidOperationException("The document continuously changed during text layout.");
    }

    /// <summary>Checks inputs of an off-tree pagination host whose properties are published directly to this editor.</summary>
    /// <param name="document">The document being queried.</param>
    /// <param name="measurer">The current measurement service.</param>
    /// <param name="width">The available width.</param>
    /// <returns>Whether the source layout is still current without resolving the inherited font and text options again.</returns>
    private bool CanReuseDetachedSourceLayout(Documents.FlowDocument document, ITextMeasurer? measurer, double width)
    {
        var key = _cachedLayoutKey;
        return _isLayoutSource && PageContext is not null && Parent is null && ParentVisual is null
            && ReferenceEquals(document.Parent ?? document.FormattingOwner, this)
            && CanUsePublishedSourceLayout(document, key, width)
            && CanReuseLayout(document, measurer, key);
    }

    /// <summary>Checks the dimensions and property source of the cached layout.</summary>
    /// <param name="document">The document whose properties were resolved.</param>
    /// <param name="key">The captured layout inputs.</param>
    /// <param name="width">The available width.</param>
    /// <returns>Whether the cache can be checked without invoking property value hooks.</returns>
    private bool CanUsePublishedSourceLayout(Documents.FlowDocument document, in RichLayoutKey key, double width) =>
        document.GetType() == typeof(Documents.FlowDocument)
        && key.WidthBits == BitConverter.DoubleToInt64Bits(width)
        && key.HostPixelsPerDipBits == BitConverter.DoubleToInt64Bits(GetHostPixelsPerDip())
        && HasPublishedLocalInputs(this) && HasPublishedLocalInputs(document);

    /// <summary>Builds and publishes geometry after a cache miss so the layout callback is created only when needed.</summary>
    /// <param name="document">The document to lay out.</param>
    /// <param name="measurer">The current measurement service.</param>
    /// <param name="key">The inputs captured before building.</param>
    /// <param name="width">The available width.</param>
    /// <returns>The geometry, or null when superseded during layout.</returns>
    private RichLayout? BuildLayoutOnCacheMiss(Documents.FlowDocument document, ITextMeasurer? measurer, RichLayoutKey key, double width)
    {
        var invocation = ++_richLayoutInvocation;
        var page = PageContext;
        bool IsCurrent() => invocation == _richLayoutInvocation && IsRichSourceCurrent(document, key.Generation, measurer);
        if (TryUpdateLayout(document, measurer, in key, width, IsCurrent) is { } updated)
        {
            CountLayoutBuild();
            return updated;
        }

        var builder = new FlowBlockLayoutBuilder(document, width, measurer, IsCurrent, page, BitConverter.Int64BitsToDouble(key.HostPixelsPerDipBits));
        if (page is null)
        {
            builder.KeepCheckpoints();
        }

        var layout = builder.Build();
        CountLayoutBuild();
        if (layout is null || !IsCurrent() || PageContext != page
            || BitConverter.DoubleToInt64Bits(GetHostPixelsPerDip()) != key.HostPixelsPerDipBits)
        {
            return null;
        }

        return document.HasActiveMutation ? layout : CacheLayout(document, measurer, key, layout);
    }

    /// <summary>Keeps a layout for reuse until its inputs change.</summary>
    /// <param name="document">The document that was laid out.</param>
    /// <param name="measurer">The measurement service that was used.</param>
    /// <param name="key">The inputs captured before the layout was built.</param>
    /// <param name="layout">The layout.</param>
    /// <returns>The layout that is kept.</returns>
    private RichLayout CacheLayout(Documents.FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key, RichLayout layout)
    {
        List<RichInlineMeasureState>? inlineStates = null;
        foreach (var glyph in layout.Glyphs)
        {
            if (glyph.Element is Documents.InlineUIContainer { Child: { } child })
            {
                inlineStates ??= [];
                if (child is Documents.FlowMeasureProxy standIn)
                {
                    var (constraint, desiredSize) = standIn.LineMeasurement;
                    inlineStates.Add(new(child, desiredSize, constraint));
                }
                else
                {
                    inlineStates.Add(new(child, child.DesiredSize, null));
                }
            }
        }

        AddBlockMeasureStates(layout.Root, ref inlineStates);
        StoreCachedLayout(document, measurer, in key, layout, inlineStates);
        return layout;
    }

    /// <summary>Retains a layout and what it was built for.</summary>
    /// <param name="document">The document that was laid out.</param>
    /// <param name="measurer">The measurement service that was used.</param>
    /// <param name="key">The inputs of the layout.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="inlineStates">The measured sizes of the hosted visuals, or null when there are none.</param>
    private void StoreCachedLayout(Documents.FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key, RichLayout layout, List<RichInlineMeasureState>? inlineStates)
    {
        document.ForgetBlockEdits(key.Generation);
        _cachedLayoutDocument = document;
        _cachedLayoutMeasurer = measurer;
        _cachedLayoutKey = key;
        _cachedLayoutPage = PageContext;
        _cachedInlineMeasureStates = inlineStates;
        _cachedLayout = layout;
        _cachedLayoutInvocation = _richLayoutInvocation;
        _cachedLayoutBuiltBeforeMeasure = !IsMeasureValid;
        _cachedLayoutMeasured = false;
    }

    /// <summary>Takes the layout that an incremental layout handed over, when it was made for the inputs of the request.</summary>
    /// <param name="document">The document being queried.</param>
    /// <param name="measurer">The current measurement service.</param>
    /// <param name="key">The inputs of the request.</param>
    /// <returns>The layout, or null when none was handed over or its inputs differ.</returns>
    private RichLayout? TakeAdoptedLayout(Documents.FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key)
    {
        var adopted = _adoptedLayout;
        _adoptedLayout = null;
        if (adopted is null || document.HasActiveMutation || !ReferenceEquals(adopted.Layout.Document, document)
            || !ReferenceEquals(adopted.Layout.Measurer, measurer) || adopted.Key != key || adopted.Page != PageContext)
        {
            return null;
        }

        var layout = CacheLayout(document, measurer, key, adopted.Layout);
        return CanReuseLayout(document, measurer, key) ? layout : null;
    }

    /// <summary>Rejects snapshots superseded by document replacement, mutation or a new measuring service.</summary>
    /// <param name="document">The captured document.</param>
    /// <param name="generation">Its captured layout generation.</param>
    /// <param name="measurer">The captured measuring service.</param>
    /// <returns>Whether callbacks may still publish this snapshot.</returns>
    private bool IsRichSourceCurrent(Documents.FlowDocument document, long generation, ITextMeasurer? measurer) =>
        ReferenceEquals(Document, document) && document.LayoutGeneration == generation && ReferenceEquals(TextServices.Measurer, measurer);

    /// <summary>Checks whether retained geometry matches stable document and measurement inputs.</summary>
    /// <param name="document">The document being queried.</param>
    /// <param name="measurer">The current measurement service.</param>
    /// <param name="key">The inputs captured before layout callbacks.</param>
    /// <param name="measureProxies">Whether this request can measure pagination stand-ins.</param>
    /// <returns>Whether the retained geometry can be reused.</returns>
    private bool CanReuseLayout(Documents.FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key, bool measureProxies = true)
    {
        var invocation = _richLayoutInvocation;
        if (!CachedLayoutMatches(document, measurer, key))
        {
            return false;
        }

        // A stand-in may measure its target when its last available size differs. Measurement can call back into layout.
        return _cachedInlineMeasureStates is null || (AreInlineMeasurementsCurrent(measureProxies) && invocation == _richLayoutInvocation
            && CachedLayoutMatches(document, TextServices.Measurer, key)
            && key.HostPixelsPerDipBits == BitConverter.DoubleToInt64Bits(GetHostPixelsPerDip()));
    }

    /// <summary>Checks the cached layout's inputs without invoking measurement callbacks.</summary>
    /// <param name="document">The document being queried.</param>
    /// <param name="measurer">The current measurement service.</param>
    /// <param name="key">The captured inputs.</param>
    /// <returns>Whether the geometry is for these inputs.</returns>
    private bool CachedLayoutMatches(Documents.FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key) =>
        !document.HasActiveMutation && ReferenceEquals(document, _cachedLayoutDocument) && ReferenceEquals(measurer, _cachedLayoutMeasurer)
        && key == _cachedLayoutKey && PageContext == _cachedLayoutPage
        && key.Generation == document.LayoutGeneration && key.ResourceVersion == ResourceDictionary.GetVersion();

    /// <summary>Discards geometry when a measure pass must observe mutable inputs.</summary>
    private void InvalidateRichLayout()
    {
        _richLayoutInvocation++;
        DiscardCachedLayout();
    }

    /// <summary>
    /// Discards the retained geometry for a measure of the text box, which lays the document out again so that an explicit invalidation of the measure observes
    /// changes of a measurement service that kept its identity. Geometry that was built after the measure was invalidated and has not been invalidated since
    /// already observed such changes and no measure used it yet, so a text box that lays out its own document keeps it.
    /// </summary>
    private void InvalidateRichLayoutForMeasure()
    {
        if (_cachedLayout is not null && _cachedLayoutBuiltBeforeMeasure && !_cachedLayoutMeasured && _cachedLayoutInvocation == _richLayoutInvocation && !ShowsPageElements && PageContext is null)
        {
            return;
        }

        InvalidateRichLayout();
    }

    /// <summary>Forgets the retained geometry without cancelling a layout that is being built.</summary>
    private void DiscardCachedLayout()
    {
        _cachedLayout = null;
        _cachedLayoutDocument = null;
        _cachedLayoutMeasurer = null;
        _cachedLayoutPage = null;
        _cachedInlineMeasureStates = null;
        DiscardEditBase();
    }

    /// <summary>Checks whether hosted visuals still have their measured dimensions.</summary>
    /// <param name="measureProxies">Whether to measure the target of a pagination stand-in.</param>
    /// <returns>Whether the retained inline measurements remain valid.</returns>
    private bool AreInlineMeasurementsCurrent(bool measureProxies)
    {
        if (_cachedInlineMeasureStates is not { } states)
        {
            return true;
        }

        foreach (var state in states)
        {
            var current = state.Child is Documents.FlowMeasureProxy standIn
                ? measureProxies && state.ProxyConstraint is { } constraint && standIn.MeasureTarget(constraint) == state.DesiredSize && standIn.Target.IsMeasureValid
                : state.Child.IsMeasureValid && state.Child.DesiredSize == state.DesiredSize;
            if (!current)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures document layout inputs independently of mutable services.</summary>
    /// <param name="ResourceVersion">The resource generation used to resolve formatting.</param>
    /// <param name="Generation">The document content and formatting generation.</param>
    /// <param name="WidthBits">The available width bits.</param>
    /// <param name="HostPixelsPerDipBits">The scale supplied to runs, including locally formatted display-mode runs.</param>
    /// <param name="FlowDirection">The direction inherited by the document.</param>
    /// <param name="Font">The font inherited by the document.</param>
    /// <param name="RunOptions">The text formatting mode, language and number substitution of the document.</param>
    private readonly record struct RichLayoutKey(
        long ResourceVersion,
        long Generation,
        long WidthBits,
        long HostPixelsPerDipBits,
        FlowDirection FlowDirection,
        RichFontKey Font,
        RichTextOptionsKey RunOptions);

    /// <summary>Captures the font using equality that does not box WPF font value types.</summary>
    /// <param name="FontFamily">The inherited font family.</param>
    /// <param name="FontSizeBits">The inherited font size bits.</param>
    /// <param name="FontWeight">The inherited font weight.</param>
    /// <param name="FontStyle">The inherited font style.</param>
    /// <param name="FontStretch">The inherited font stretch.</param>
    private readonly record struct RichFontKey(
        FontFamily FontFamily,
        long FontSizeBits,
        FontWeight FontWeight,
        FontStyle FontStyle,
        FontStretch FontStretch)
    {
        /// <summary>Compares the font values through their typed operators.</summary>
        /// <param name="other">The inputs to compare.</param>
        /// <returns>Whether both keys represent the same layout inputs.</returns>
        public bool Equals(RichFontKey other) =>
            FontSizeBits == other.FontSizeBits && FontWeight == other.FontWeight && FontStyle == other.FontStyle && FontStretch == other.FontStretch
            && EqualityComparer<FontFamily>.Default.Equals(FontFamily, other.FontFamily);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(FontFamily, FontSizeBits, FontWeight, FontStyle, FontStretch);
    }

    /// <summary>Captures the measurement of an embedded visual.</summary>
    /// <param name="Child">The measured visual.</param>
    /// <param name="DesiredSize">The desired size the layout used.</param>
    /// <param name="ProxyConstraint">The constraint used to measure the target of a pagination stand-in.</param>
    private readonly record struct RichInlineMeasureState(UIElement Child, Size DesiredSize, Size? ProxyConstraint);

    /// <summary>Provides RichLayoutBuilder.</summary>
    private sealed partial class RichLayoutBuilder
    {
        /// <summary>The symbol positions captured for the current layout pass.</summary>
        private readonly Documents.TextSymbolSnapshot _symbols;

        /// <summary>Stores document.</summary>
        private readonly Documents.FlowDocument _document;

        /// <summary>Stores width.</summary>
        private readonly double _width;

        /// <summary>Checks authority after callbacks.</summary>
        private readonly Func<bool> _isCurrent;

        /// <summary>Stores glyphs.</summary>
        private readonly List<RichGlyph> _glyphs = [];

        /// <summary>Stores chunks.</summary>
        private readonly List<RichChunk> _chunks = [];

        /// <summary>Stores the device scale of the host, which is the scale of the runs that are measured in display mode.</summary>
        private double _hostPixelsPerDip;

        /// <summary>Captures resources once per effect identity.</summary>
        private TextEffectRenderSupport.TextEffectCapture? _effectCapture;

        /// <summary>Stores x.</summary>
        private double _x;

        /// <summary>Stores the active paragraph identity.</summary>
        private Documents.Paragraph? _paragraph;

        /// <summary>Stores the first-line indentation or zero for continuation lines.</summary>
        private double _lineStart;

        /// <summary>Stores y.</summary>
        private double _y;

        /// <summary>Stores lineHeight.</summary>
        private double _lineHeight;

        /// <summary>Stores maximum.</summary>
        private double _maximum;

        /// <summary>Stores glyphLineStart.</summary>
        private int _glyphLineStart;

        /// <summary>Stores chunkLineStart.</summary>
        private int _chunkLineStart;

        /// <summary>Stores the current visual line identity.</summary>
        private int _lineOrdinal;

        /// <summary>Stores alignment.</summary>
        private TextAlignment _alignment;

        /// <summary>Stores the element whose text options were read last.</summary>
        private Documents.TextElement? _optionsElement;

        /// <summary>Stores the text options of <see cref="_optionsElement"/>.</summary>
        private RunTextOptions _options = RunTextOptions.Ideal;

        /// <summary>Stores the height of an empty line.</summary>
        private double _baseLineHeight;

        /// <summary>Stores whether lines have exactly the base height.</summary>
        private bool _exactLineHeight;

        /// <summary>Initializes a new instance of the <see cref = "RichLayoutBuilder"/> class.</summary>
        /// <param name = "document">The document value.</param>
        /// <param name="symbols">The symbol positions captured for the layout.</param>
        /// <param name = "width">The width value.</param>
        /// <param name="isCurrent">The publication authority check.</param>
        /// <param name="firstLine">The identity of the first visual line.</param>
        /// <param name="exclusions">The areas of floaters and figures that text flows around, relative to the content of the paragraph, or null.</param>
        /// <param name="anchors">The host that lays out the floaters and figures that are anchored in the text, or null when there are none.</param>
        internal RichLayoutBuilder(
            Documents.FlowDocument document,
            Documents.TextSymbolSnapshot symbols,
            double width,
            Func<bool> isCurrent,
            int firstLine,
            Documents.FlowExclusion[]? exclusions = null,
            IAnchorHost? anchors = null)
        {
            _document = document;
            _symbols = symbols;
            _isCurrent = isCurrent;
            _width = width;
            _baseLineHeight = document.FontSize * RichLineHeightRatio;
            _lineHeight = _baseLineHeight;
            _lineOrdinal = firstLine;
            _lineRight = width;
            _anchors = anchors;
            _exclusions.AddRange(exclusions ?? []);
        }

        /// <summary>Gets the laid out glyphs of the text that was built.</summary>
        internal List<RichGlyph> Glyphs => _glyphs;

        /// <summary>Gets the laid out chunks of the text that was built.</summary>
        internal List<RichChunk> Chunks => _chunks;

        /// <summary>Gets the height of the lines that were built.</summary>
        internal double ContentHeight => _glyphs.Count > _glyphLineStart ? _y + _lineHeight : _y;

        /// <summary>Gets the horizontal position of the end of the text on its last line.</summary>
        internal double EndX => _x + GetLineShift();

        /// <summary>Gets the top of the last line.</summary>
        internal double EndY => _y;

        /// <summary>Gets the height of the last line.</summary>
        internal double EndLineHeight => _lineHeight;

        /// <summary>Gets the width of the widest line.</summary>
        internal double MaxWidth => Math.Max(_maximum, _x);

        /// <summary>Gets the identity of the visual line after the lines that were built.</summary>
        internal int NextLineOrdinal => _glyphs.Count > _glyphLineStart ? _lineOrdinal + 1 : _lineOrdinal;

        /// <summary>Gets the baseline of the first formatted text line.</summary>
        internal double FirstLineBaseline { get; private set; } = -1;

        /// <summary>Sets the device scale of the host, which is the scale of the runs that are measured in display mode.</summary>
        /// <param name="pixelsPerDip">The device scale of the host.</param>
        internal void SetHostPixelsPerDip(double pixelsPerDip) => _hostPixelsPerDip = pixelsPerDip;

        /// <summary>Lays out the segments of one or more paragraphs.</summary>
        /// <param name="segments">The text segments of the document.</param>
        /// <param name="from">The index of the first segment to lay out.</param>
        /// <param name="to">The index after the last segment to lay out.</param>
        /// <param name="lineHeight">The explicit line height, or NaN for the height of the font.</param>
        /// <param name="exactLineHeight">Whether every line has exactly the explicit line height.</param>
        /// <param name="alignment">The alignment of the lines, relative to the left.</param>
        /// <returns>Whether the source of the layout is still current.</returns>
        internal bool BuildRange(List<Documents.FlowDocument.DocumentSegment> segments, int from, int to, double lineHeight, bool exactLineHeight, TextAlignment alignment)
        {
            _hasExplicitLineHeight = !double.IsNaN(lineHeight);
            if (_hasExplicitLineHeight)
            {
                _baseLineHeight = lineHeight;
                _lineHeight = lineHeight;
            }

            _exactLineHeight = exactLineHeight && !double.IsNaN(lineHeight);
            var owner = segments[from].Paragraph;
            _alignment = alignment;
            EnterParagraph(owner);
            PlanParagraph(segments, from, to);
            for (var index = from; index < to; index++)
            {
                if (ConsumeAnchored(segments, ref index, owner))
                {
                    continue;
                }

                var segment = segments[index];
                EnterParagraph(segment.Paragraph);
                AppendSegment(segment, index == segments.Count - 1 && segment.IsParagraphBreak);
                if (!_isCurrent())
                {
                    return false;
                }
            }

            AlignLine(false);
            return true;
        }

        /// <summary>Finds the first text element after a word.</summary>
        /// <param name="text">The text.</param>
        /// <param name="boundaries">The text element boundaries.</param>
        /// <param name="index">The word's first boundary.</param>
        /// <returns>The boundary after the word.</returns>
        private static int FindWordEnd(string text, int[] boundaries, int index)
        {
            index++;
            while (index < boundaries.Length)
            {
                var end = index + 1 < boundaries.Length ? boundaries[index + 1] : text.Length;
                if (string.IsNullOrWhiteSpace(text[boundaries[index]..end]))
                {
                    break;
                }

                index++;
            }

            return index;
        }

        /// <summary>Recognizes a paragraph or line break.</summary>
        /// <param name="text">The text element.</param>
        /// <returns>Whether the element ends the line.</returns>
        private static bool IsBreak(ReadOnlySpan<char> text) => text is "\r\n" or "\r" or "\n";

        /// <summary>Classifies an existing shaped slice without allocating its text.</summary>
        /// <param name="text">The UTF-16 range represented by a glyph.</param>
        /// <returns>The layout-relevant text properties.</returns>
        private static GlyphTextKind ClassifyGlyphText(ReadOnlySpan<char> text)
        {
            if (text.IsEmpty)
            {
                return GlyphTextKind.Empty;
            }

            if (!text.IsWhiteSpace())
            {
                return GlyphTextKind.Text;
            }

            return IsBreak(text) ? GlyphTextKind.LineBreak : GlyphTextKind.Whitespace;
        }

        /// <summary>Adds a partition edge only when it divides visible leaf content.</summary>
        /// <param name="edges">The local UTF-16 partition edges.</param>
        /// <param name="edge">The absolute effect edge mapped into the leaf.</param>
        /// <param name="text">The leaf's UTF-16 text.</param>
        private static void AddEffectEdge(List<int> edges, long edge, string text)
        {
            if (edge <= 0 || edge >= text.Length)
            {
                return;
            }

            var offset = (int)edge;
            if (text[offset - 1] == '\r' && text[offset] == '\n')
            {
                // A structural CRLF remains one break even when its invisible characters
                // have different effects. Resolve the following visible text at its own CP.
                offset++;
            }

            edges.Add(offset);
        }

        /// <summary>Aligns the current line and applies explicit baseline scaling.</summary>
        /// <param name="justify">Whether to justify the line.</param>
        private void AlignLine(bool justify)
        {
            var inlineBaseline = PrepareInlineBaseline();
            var textBaseline = inlineBaseline >= 0 ? inlineBaseline : PrepareTextBaseline();
            var shift = GetLineShift();
            var spacing = GetJustificationSpacing(justify);
            var extra = 0.0;
            for (var index = _glyphLineStart; index < _glyphs.Count; index++)
            {
                var glyph = _glyphs[index];
                var space = glyph.IsWhitespace;
                glyph.Align(shift, extra, _lineHeight, space ? spacing : 0);
                AlignInlineChild(glyph, inlineBaseline);
                if (space && glyph.HasText)
                {
                    extra += spacing;
                }
            }

            extra = 0;
            for (var index = _chunkLineStart; index < _chunks.Count; index++)
            {
                var chunk = _chunks[index];
                var verticalShift = textBaseline >= 0
                    ? textBaseline - TextServices.MeasureBaseline(chunk.Text, chunk.BaselineFontSize, chunk.Face)
                    : ExactBaselineShift(chunk);

                _chunks[index] = chunk with
                {
                    X = chunk.X + shift + extra,
                    Y = chunk.Y + verticalShift,
                    Height = _lineHeight,
                    LineOriginX = shift,
                };
                if (string.IsNullOrWhiteSpace(chunk.Text))
                {
                    extra += spacing;
                }
            }
        }

        /// <summary>Finds the shared baseline of a normal line containing multiple text runs.</summary>
        /// <returns>The common baseline, or minus one when individual metrics suffice.</returns>
        private double PrepareTextBaseline()
        {
            if (_exactLineHeight || _chunks.Count - _chunkLineStart <= 1)
            {
                return -1;
            }

            var baseline = 0D;
            var descent = 0D;
            for (var index = _chunkLineStart; index < _chunks.Count; index++)
            {
                var chunk = _chunks[index];
                var runBaseline = TextServices.MeasureBaseline(chunk.Text, chunk.BaselineFontSize, chunk.Face);
                baseline = Math.Max(baseline, runBaseline);
                descent = Math.Max(descent, TextServices.MeasureFormatted(chunk.Text, chunk.BaselineFontSize, chunk.Face).Height - runBaseline);
            }

            _lineHeight = Math.Max(_lineHeight, baseline + descent);
            if (_y == 0)
            {
                FirstLineBaseline = baseline;
            }

            return baseline;
        }

        /// <summary>Positions an exact-height text baseline within its line box.</summary>
        /// <param name="chunk">The text partition.</param>
        /// <returns>The change of the text origin.</returns>
        private double ExactBaselineShift(RichChunk chunk)
        {
            if (!_exactLineHeight)
            {
                return 0;
            }

            var baseline = TextServices.MeasureBaseline(chunk.Text, chunk.BaselineFontSize, chunk.Face);
            var naturalHeight = TextServices.MeasureFormatted(chunk.Text, chunk.BaselineFontSize, chunk.Face).Height;
            var shift = naturalHeight > 0 ? baseline * ((_lineHeight / naturalHeight) - 1) : 0;
            if (_y == 0)
            {
                FirstLineBaseline = Math.Max(FirstLineBaseline, baseline + shift);
            }

            return shift;
        }

        /// <summary>Provides AppendLongToken.</summary>
        /// <param name = "text">The text value.</param>
        /// <param name = "start">The start value.</param>
        /// <param name = "element">The element value.</param>
        /// <param name = "face">The face value.</param>
        /// <param name="symbolStart">The token's absolute symbol start.</param>
        /// <param name="effects">The active effects covering the token.</param>
        private void AppendLongToken(string text, int start, Documents.TextElement element, Typeface face, int symbolStart, TextEffectSnapshot[] effects)
        {
            var boundaries = Globalization.StringInfo.ParseCombiningCharacters(text);
            var first = 0;
            for (var index = 1; index <= boundaries.Length; index++)
            {
                var end = index < boundaries.Length ? boundaries[index] : text.Length;
                var fragment = text[boundaries[first]..end];
                var exceedsWidth = index > first + 1 && MeasureGlyph(fragment, element, face, _width).Width > _lineRight - _lineStart;
                if (!_isCurrent())
                {
                    return;
                }

                if (exceedsWidth)
                {
                    var split = boundaries[index - 1];
                    AppendToken(text[boundaries[first]..split], start + boundaries[first], element, face, false, symbolStart + boundaries[first], effects);
                    if (!_isCurrent())
                    {
                        return;
                    }

                    FinishLine(true);
                    first = index - 1;
                }
            }

            if (!_isCurrent())
            {
                return;
            }

            AppendToken(text[boundaries[first]..], start + boundaries[first], element, face, false, symbolStart + boundaries[first], effects);
        }

        /// <summary>Provides AppendSegment.</summary>
        /// <param name = "segment">The segment value.</param>
        /// <param name="terminalParagraph">Whether this is the document's terminal paragraph break.</param>
        private void AppendSegment(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph)
        {
            var symbolStart = _symbols.GetElementOffsets(segment.Element).ContentStart;
            var collection = segment.Element is Documents.Run ? segment.Element.TextEffects : null;
            if (collection is null || collection.Count == 0)
            {
                AppendSegmentRange(segment, terminalParagraph, 0, segment.Text.Length, symbolStart, []);
                return;
            }

            var capture = _effectCapture ??= new();
            capture.Position = symbolStart;
            var range = capture.Capture(collection);
            if (!_isCurrent())
            {
                return;
            }

            AppendEffectPartitions(segment, terminalParagraph, symbolStart, range);
        }

        /// <summary>Partitions the leaf at absolute effect boundaries before lexical shaping.</summary>
        /// <param name="segment">The document segment.</param>
        /// <param name="terminalParagraph">Whether this is the final paragraph break.</param>
        /// <param name="symbolStart">The absolute first content symbol.</param>
        /// <param name="range">The captured leaf effects.</param>
        private void AppendEffectPartitions(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph, int symbolStart, TextEffectRenderSupport.TextEffectRange range)
        {
            List<int> edges = [0, segment.Text.Length];
            foreach (var effect in range.Effects)
            {
                if (effect.End > effect.Start)
                {
                    AddEffectEdge(edges, (long)effect.Start - symbolStart, segment.Text);
                    AddEffectEdge(edges, (long)effect.End - symbolStart, segment.Text);
                }
            }

            edges.Sort();
            for (var index = 1; index < edges.Count && _isCurrent(); index++)
            {
                var start = edges[index - 1];
                var end = edges[index];
                if (end > start)
                {
                    var active = TextEffectRenderSupport.GetActive(range, start);
                    AppendSegmentRange(segment, terminalParagraph, start, end - start, symbolStart + start, active);
                }
            }
        }

        /// <summary>Measures and shapes a leaf partition with a uniform active effect set.</summary>
        /// <param name="segment">The visible document segment.</param>
        /// <param name="terminalParagraph">Whether this is the terminal paragraph break.</param>
        /// <param name="leafOffset">The partition offset within the leaf.</param>
        /// <param name="length">The partition length.</param>
        /// <param name="symbolStart">The partition's absolute symbol start.</param>
        /// <param name="effects">The ordered active effects.</param>
        private void AppendSegmentRange(Documents.FlowDocument.DocumentSegment segment, bool terminalParagraph, int leafOffset, int length, int symbolStart, TextEffectSnapshot[] effects)
        {
            var text = segment.Text.Substring(leafOffset, length);
            var boundaries = Globalization.StringInfo.ParseCombiningCharacters(text);
            var face = new Typeface(segment.Element.FontFamily, segment.Element.FontStyle, segment.Element.FontWeight, segment.Element.FontStretch);
            var index = 0;
            while (index < boundaries.Length)
            {
                var start = boundaries[index];
                var next = index + 1 < boundaries.Length ? boundaries[index + 1] : text.Length;
                var first = text[start..next];
                if (IsBreak(first))
                {
                    AppendBreak(segment.Start + leafOffset + start, first.Length, segment.Element, terminalParagraph);

                    index++;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(first))
                {
                    index = FindWordEnd(text, boundaries, index);
                    next = index < boundaries.Length ? boundaries[index] : text.Length;
                }
                else
                {
                    index++;
                }

                AppendToken(text[start..next], segment.Start + leafOffset + start, segment.Element, face, true, symbolStart + start, effects);
                if (!_isCurrent())
                {
                    return;
                }
            }
        }

        /// <summary>Appends the editor projection of a paragraph or explicit line break.</summary>
        /// <param name="start">The editor UTF-16 offset.</param>
        /// <param name="length">The projected break length.</param>
        /// <param name="element">The owning leaf or paragraph.</param>
        /// <param name="terminalParagraph">Whether this is the final paragraph break.</param>
        private void AppendBreak(int start, int length, Documents.TextElement element, bool terminalParagraph)
        {
            _glyphs.Add(new(start, length, GlyphTextKind.Empty, _x, _y, 1, _lineHeight, element, _lineOrdinal, false));
            if (terminalParagraph)
            {
                return;
            }

            FinishLine(false);
        }

        /// <summary>Provides AppendToken.</summary>
        /// <param name = "text">The text value.</param>
        /// <param name = "start">The start value.</param>
        /// <param name = "element">The element value.</param>
        /// <param name = "face">The face value.</param>
        /// <param name = "canSplit">The canSplit value.</param>
        /// <param name="symbolStart">The token's absolute symbol start.</param>
        /// <param name="effects">The active effects covering the token.</param>
        private void AppendToken(string text, int start, Documents.TextElement element, Typeface face, bool canSplit, int symbolStart, TextEffectSnapshot[] effects)
        {
            var size = MeasureGlyph(text, element, face, _width);
            if (TryBreakToken(text, start, (element, face), (symbolStart, effects), (canSplit, size.Width)))
            {
                return;
            }

            if (_glyphs.Count > _glyphLineStart && _x + size.Width > _lineRight && !string.IsNullOrWhiteSpace(text))
            {
                FinishLine(true);
            }

            FitBesideAnchors(text, size.Width);

            if (canSplit && size.Width > _lineRight - _lineStart && text.Length > 1)
            {
                AppendLongToken(text, start, element, face, symbolStart, effects);
                return;
            }

            if (!_exactLineHeight)
            {
                _lineHeight = Math.Max(_lineHeight, size.Height);
            }

            if (element is Documents.InlineUIContainer container)
            {
                TrackInlineBaseline(container, face);
                _glyphs.Add(new(start, text.Length, ClassifyGlyphText(text), _x, _y, size.Width, _lineHeight, element, _lineOrdinal, false));
            }
            else
            {
                AppendTextGlyphs(text, start, element, face, symbolStart, effects, size);
            }

            _x += size.Width;
        }

        /// <summary>Captures shaped cluster geometry and one uniformly effected drawing chunk.</summary>
        /// <param name="text">The text partition.</param>
        /// <param name="start">Its editor UTF-16 offset.</param>
        /// <param name="element">The owning text leaf.</param>
        /// <param name="face">The captured font face.</param>
        /// <param name="symbolStart">Its absolute symbol offset.</param>
        /// <param name="effects">The active ordered effects.</param>
        /// <param name="size">The measured partition size.</param>
        private void AppendTextGlyphs(string text, int start, Documents.TextElement element, Typeface face, int symbolStart, TextEffectSnapshot[] effects, Size size)
        {
            var options = OptionsFor(element);
            var fontSize = options.ScriptFontSize(text, element.FontSize, face);
            var clusters = options.Shape(text, fontSize, face);
            if (!_isCurrent())
            {
                return;
            }

            foreach (var cluster in clusters)
            {
                var glyph = new RichGlyph(
                    start + cluster.Start,
                    cluster.Length,
                    ClassifyGlyphText(text.AsSpan(cluster.Start, cluster.Length)),
                    _x + cluster.X,
                    _y,
                    cluster.Width,
                    _lineHeight,
                    element,
                    _lineOrdinal,
                    cluster.IsRightToLeft);
                _glyphs.Add(glyph);
            }

            var foreground = TextEffectRenderSupport.ResolveForeground(element.Foreground, effects);
            _chunks.Add(new(text, _x, _y, size.Width, _lineHeight, element, face, symbolStart, effects, fontSize, foreground) { TextStart = start, Options = options });
        }

        /// <summary>Provides FinishLine.</summary>
        /// <param name = "justify">The justify value.</param>
        private void FinishLine(bool justify)
        {
            if (justify)
            {
                TrimTrailingWhitespace();
            }

            AlignLine(justify);
            _maximum = Math.Max(_maximum, _x);
            if (justify && BeginNextFragment())
            {
                return;
            }

            _y += _lineHeight;
            _lineHeight = _baseLineHeight;
            _glyphLineStart = _glyphs.Count;
            _chunkLineStart = _chunks.Count;
            _lineOrdinal++;
            BeginLine(0);
        }

        /// <summary>Provides GetJustificationSpacing.</summary>
        /// <param name = "justify">The justify value.</param>
        /// <returns>The operation result.</returns>
        private double GetJustificationSpacing(bool justify)
        {
            if (!justify || _alignment != TextAlignment.Justify || !double.IsFinite(_width))
            {
                return 0;
            }

            var spaces = 0;
            var lastText = GetLastTextGlyphIndex();
            for (var index = _glyphLineStart; index < lastText; index++)
            {
                var glyph = _glyphs[index];
                if (glyph.HasText && glyph.IsWhitespace)
                {
                    spaces++;
                }
            }

            return spaces == 0 ? 0 : Math.Max(0, _lineRight - _x) / spaces;
        }

        /// <summary>Computes the current line's alignment offset.</summary>
        /// <returns>The horizontal alignment offset.</returns>
        private double GetLineShift()
        {
            return !double.IsFinite(_width) ? 0 : _alignment switch
            {
                TextAlignment.Center => Math.Max(0, _lineRight - _x) * HalfLine,
                TextAlignment.Right => Math.Max(0, _lineRight - _x),
                _ => 0,
            };
        }

        /// <summary>Finds the final non-whitespace glyph on the active line.</summary>
        /// <returns>The glyph index, or the line start for an empty line.</returns>
        private int GetLastTextGlyphIndex()
        {
            for (var index = _glyphs.Count - 1; index >= _glyphLineStart; index--)
            {
                if (!_glyphs[index].IsWhitespace)
                {
                    return index;
                }
            }

            return _glyphLineStart;
        }

        /// <summary>Excludes wrapping whitespace from line alignment.</summary>
        private void TrimTrailingWhitespace()
        {
            for (var index = _glyphs.Count - 1; index >= _glyphLineStart; index--)
            {
                var glyph = _glyphs[index];
                if (!glyph.HasText || !glyph.IsWhitespace)
                {
                    break;
                }

                _x = Math.Max(_lineStart, _x - glyph.Width);
            }
        }
    }

    /// <summary>Stores layout and pointer data for one shaped glyph.</summary>
    /// <param name = "Start">The Start value.</param>
    /// <param name = "Length">The Length value.</param>
    /// <param name = "TextKind">The layout-relevant glyph text properties.</param>
    /// <param name = "X">The X value.</param>
    /// <param name = "Y">The Y value.</param>
    /// <param name = "Width">The Width value.</param>
    /// <param name = "Height">The Height value.</param>
    /// <param name = "Element">The Element value.</param>
    /// <param name = "LineOrdinal">The visual line identity.</param>
    /// <param name = "IsRightToLeft">The IsRightToLeft value.</param>
    private sealed record RichGlyph(
        int Start,
        int Length,
        GlyphTextKind TextKind,
        double X,
        double Y,
        double Width,
        double Height,
        Documents.TextElement Element,
        int LineOrdinal,
        bool IsRightToLeft)
    {
        /// <summary>The UTF-16 offset of the first character of the glyph.</summary>
        private int _start = Start;

        /// <summary>The current horizontal origin during layout.</summary>
        private double _x = X;

        /// <summary>The current vertical origin during layout.</summary>
        private double _y = Y;

        /// <summary>The current glyph width during layout.</summary>
        private double _width = Width;

        /// <summary>The current line height during layout.</summary>
        private double _height = Height;

        /// <summary>The visual line identity.</summary>
        private int _lineOrdinal = LineOrdinal;

        /// <summary>The vertical origin before the glyph was moved from paragraph space to document space, which gives the origin back exactly for any other place of the paragraph.</summary>
        private double _originY;

        /// <summary>Gets the UTF-16 offset of the first character of the glyph.</summary>
        public int Start => _start;

        /// <summary>Gets the horizontal position.</summary>
        public double X => _x;

        /// <summary>Gets the vertical position.</summary>
        public double Y => _y;

        /// <summary>Gets the arranged width.</summary>
        public double Width => _width;

        /// <summary>Gets the arranged line height.</summary>
        public double Height => _height;

        /// <summary>Gets the visual line identity.</summary>
        public int LineOrdinal
        {
            get => _lineOrdinal;
            init => _lineOrdinal = value;
        }

        /// <summary>Gets whether this glyph contains text.</summary>
        internal bool HasText => TextKind != GlyphTextKind.Empty;

        /// <summary>Gets whether this glyph contains no non-whitespace characters.</summary>
        internal bool IsWhitespace => TextKind != GlyphTextKind.Text;

        /// <summary>Applies line alignment before this glyph is published.</summary>
        /// <param name="shift">The line alignment shift.</param>
        /// <param name="spacing">The accumulated word spacing before this glyph.</param>
        /// <param name="height">The final line height.</param>
        /// <param name="addedWidth">The justification space added to this glyph.</param>
        internal void Align(double shift, double spacing, double height, double addedWidth)
        {
            _x = _x + shift + spacing;
            _height = height;
            _width += addedWidth;
        }

        /// <summary>Moves the glyph after an edit in front of it changed the offsets of the text.</summary>
        /// <param name="delta">The change of the offsets.</param>
        internal void ShiftText(int delta) => _start += delta;

        /// <summary>Moves an embedded visual within its line.</summary>
        /// <param name="distance">The vertical displacement.</param>
        internal void ShiftVertical(double distance) => _y += distance;

        /// <summary>Moves the glyph after an edit in front of it changed the number of lines.</summary>
        /// <param name="delta">The change of the visual line identities.</param>
        internal void ShiftLine(int delta) => _lineOrdinal += delta;

        /// <summary>Moves the glyph to another place of its paragraph in the document, giving the origin that a layout of the paragraph there gives.</summary>
        /// <param name="offsetY">The vertical origin of the content of the paragraph.</param>
        internal void MoveTo(double offsetY) => _y = _originY + offsetY;

        /// <summary>Moves this unpublished glyph from paragraph space to document space.</summary>
        /// <param name="offsetX">The paragraph content's horizontal origin.</param>
        /// <param name="offsetY">The paragraph content's vertical origin.</param>
        internal void Translate(double offsetX, double offsetY)
        {
            _x += offsetX;
            _originY = _y;
            _y += offsetY;
        }
    }

    /// <summary>Provides RichChunk.</summary>
    /// <param name = "Text">The Text value.</param>
    /// <param name = "X">The X value.</param>
    /// <param name = "Y">The Y value.</param>
    /// <param name = "Width">The Width value.</param>
    /// <param name = "Height">The Height value.</param>
    /// <param name = "Element">The Element value.</param>
    /// <param name = "Face">The Face value.</param>
    /// <param name="SymbolStart">The absolute document symbol start.</param>
    /// <param name="Effects">The ordered active glyph effects.</param>
    /// <param name="FontSize">The captured font size.</param>
    /// <param name="Foreground">The resolved glyph foreground.</param>
    private sealed record RichChunk(
        string Text,
        double X,
        double Y,
        double Width,
        double Height,
        Documents.TextElement Element,
        Typeface Face,
        int SymbolStart,
        TextEffectSnapshot[] Effects,
        double FontSize,
        Brush Foreground)
    {
        /// <summary>The absolute document symbol start.</summary>
        private int _symbolStart = SymbolStart;

        /// <summary>The editor UTF-16 offset of the first character of the partition.</summary>
        private int _textStart;

        /// <summary>The vertical origin of the partition.</summary>
        private double _y = Y;

        /// <summary>Gets the vertical origin of the partition.</summary>
        public double Y
        {
            get => _y;
            init => _y = value;
        }

        /// <summary>Gets the absolute document symbol start.</summary>
        public int SymbolStart => _symbolStart;

        /// <summary>Gets the unreduced size for line alignment before script positioning.</summary>
        internal double BaselineFontSize => Options.IsScript ? Element.FontSize : FontSize;

        /// <summary>Gets the language, number substitution and metrics mode of the run the partition belongs to.</summary>
        internal RunTextOptions Options { get; init; } = RunTextOptions.Ideal;

        /// <summary>Gets the editor UTF-16 offset of the first character of the partition.</summary>
        internal int TextStart
        {
            get => _textStart;
            init => _textStart = value;
        }

        /// <summary>Gets the horizontal origin of the containing line visual.</summary>
        internal double LineOriginX { get; init; }

        /// <summary>Gets the vertical origin that the partition has in the paragraph, before the paragraph was placed in the document.</summary>
        internal double LocalY { get; init; }

        /// <summary>Moves the partition after an edit in front of it changed the offsets.</summary>
        /// <param name="symbolDelta">The change of the symbol offsets.</param>
        /// <param name="textDelta">The change of the text offsets.</param>
        internal void Shift(int symbolDelta, int textDelta)
        {
            _symbolStart += symbolDelta;
            _textStart += textDelta;
        }

        /// <summary>Moves the partition to another place of its paragraph in the document, giving the origin that a layout of the paragraph there gives.</summary>
        /// <param name="offsetY">The vertical origin of the content of the paragraph.</param>
        internal void MoveTo(double offsetY) => _y = LocalY + offsetY;
    }

    /// <summary>Provides RichLayout.</summary>
    /// <param name = "Glyphs">The Glyphs value.</param>
    /// <param name = "Chunks">The Chunks value.</param>
    /// <param name = "End">The End value.</param>
    /// <param name = "EndHeight">The EndHeight value.</param>
    /// <param name = "Width">The Width value.</param>
    /// <param name="Document">The captured source document.</param>
    /// <param name="Generation">The captured source generation.</param>
    /// <param name="Measurer">The captured measurement service.</param>
    private sealed record RichLayout(
        List<RichGlyph> Glyphs,
        List<RichChunk> Chunks,
        Point End,
        double EndHeight,
        double Width,
        Documents.FlowDocument Document,
        long Generation,
        ITextMeasurer? Measurer)
    {
        /// <summary>Gets the block tree of the document.</summary>
        internal Documents.FlowBlockBox? Root { get; init; }

        /// <summary>Gets the states before each top level block, from which a layout of a later copy of the document can continue, or null when none were kept.</summary>
        internal List<Documents.FlowLayoutCheckpoint>? Checkpoints { get; init; }

        /// <summary>Gets a value indicating whether no other layout shares the glyphs, chunks, boxes and states of this one, so that an edit may move them in place.</summary>
        internal bool IsOwned { get; init; }

        /// <summary>Gets the width of the widest content of the last top level block.</summary>
        internal double LastBlockExtent { get; init; }

        /// <summary>Gets the number of symbols of the snapshot that the layout was made for.</summary>
        internal int SymbolCount { get; init; }

        /// <summary>Gets the indices of the glyphs of inline user interface containers whose element is a stand-in, in order, or null when the layout has none.</summary>
        internal List<int>? StandIns { get; init; }

        /// <summary>Gets the height of the document including its last margin, or zero to use the end of the text.</summary>
        internal double ContentHeight { get; init; }

        /// <summary>Gets the height of the document.</summary>
        internal double Height => Math.Max(ContentHeight, End.Y + EndHeight);
    }

    /// <summary>A layout that was built in slices, with the inputs it was built for.</summary>
    /// <param name="Layout">The layout.</param>
    /// <param name="Key">The inputs.</param>
    /// <param name="Page">The page context used to build the layout.</param>
    private sealed record AdoptedLayout(RichLayout Layout, RichLayoutKey Key, Documents.FlowPageContext? Page);
}

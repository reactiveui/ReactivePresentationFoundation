// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Owns editable flow content and publishes document revisions.</summary>
[Markup.ContentProperty(nameof(Blocks))]
public partial class FlowDocument : TextElement
{
    /// <summary>Identifies effects applied to the document text.</summary>
    public static new readonly DependencyProperty TextEffectsProperty = TextElement.TextEffectsProperty.AddOwner(
        typeof(FlowDocument),
        new FrameworkPropertyMetadata { AffectsRender = true });

    /// <summary>Defines the paragraph separator.</summary>
    private const string ParagraphSeparator = "\r\n";

    /// <summary>The text of one embedded object position: an inline or block container that holds an element.</summary>
    private const string EmbeddedObjectText = "\uFFFC";

    /// <summary>Defines the preceding segment offset.</summary>
    private const int PreviousSegmentOffset = 2;

    /// <summary>The following run position after an inserted inline.</summary>
    private const int SplitRunOffset = 2;

    /// <summary>Stores the number of document clones that the current thread made, which the tests of the cost of an edit read.</summary>
    [ThreadStatic]
    private static long _cloneCount;

    /// <summary>Stores the number of times that the current thread built the text of a document, which the tests of the cost of an edit read.</summary>
    [ThreadStatic]
    private static long _plainTextBuildCount;

    /// <summary>Stores the lazily initialized block children.</summary>
    private BlockCollection? _blocks;

    /// <summary>Stores changeDepth.</summary>
    private int _changeDepth;

    /// <summary>Stores changePending.</summary>
    private bool _changePending;

    /// <summary>Stores the text snapshot for the current document content.</summary>
    private string? _plainText;

    /// <summary>Counts property mutations whose observers may read intermediate content.</summary>
    private int _activeMutations;

    /// <summary>Stores the editor supplying inherited formatting.</summary>
    private DependencyObject? _formattingOwner;

    /// <summary>Initializes static members of the <see cref="FlowDocument"/> class: its default style key.</summary>
    static FlowDocument() => DefaultStyleKeyProperty.OverrideMetadata(typeof(FlowDocument), new FrameworkPropertyMetadata(typeof(FlowDocument)));

    /// <summary>Initializes a new instance of the <see cref = "FlowDocument"/> class.</summary>
    public FlowDocument()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "FlowDocument"/> class.</summary>
    /// <param name = "block">The block value.</param>
    public FlowDocument(Block block)
        : this() => Blocks.Add(block);

    /// <summary>Occurs after document content or formatting changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Occurs after a value of a style, of the theme style or of a trigger changed how the document looks, which is no edit of its content.</summary>
    internal event EventHandler? PresentationChanged;

    /// <summary>Gets or sets effects applied to the text.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable TextEffects collection.")]
    public new TextEffectCollection TextEffects { get => (TextEffectCollection)GetValue(TextEffectsProperty); set => SetValue(TextEffectsProperty, value); }
#nullable restore annotations

    /// <summary>Gets the document blocks.</summary>
    [ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => (_blocks ??= new(this)).CreateView(this);

    /// <summary>Gets the current content revision.</summary>
    public long Revision { get; private set; }

    /// <summary>Gets the document start.</summary>
    public new TextPointer ContentStart => TextPointer.CreateSymbol(this, 0, LogicalDirection.Backward);

    /// <summary>Gets the document end.</summary>
    public new TextPointer ContentEnd => TextPointer.CreateSymbol(this, GetSymbolSnapshot().SymbolCount);

    /// <summary>Gets the number of document clones that the current thread made.</summary>
    internal static long CloneCount => _cloneCount;

    /// <summary>Gets the number of times that the current thread built the text of a document.</summary>
    internal static long PlainTextBuildCount => _plainTextBuildCount;

    /// <summary>Gets a value indicating whether the document is an editor snapshot that holds placeholders of embedded visuals.</summary>
    internal bool HasEmbeddedSnapshots => _embeddedSnapshots.Count != 0;

    /// <summary>Gets the generation of content and formatting visible to geometry queries.</summary>
    internal long LayoutGeneration { get; private set; }

    /// <summary>Gets whether property mutation callbacks may still change the document.</summary>
    internal bool HasActiveMutation => _activeMutations != 0;

    /// <summary>Gets or sets the editor reserving this document independently of logical ownership.</summary>
    internal RichTextBox? EditorOwner { get; set; }

    /// <summary>Gets whether the editor is still waiting for a batched document change.</summary>
    internal bool HasPendingChange => _changeDepth != 0 && _changePending;

    /// <summary>Gets or sets the editor supplying inherited formatting.</summary>
    internal DependencyObject? FormattingOwner
    {
        get => _formattingOwner;
        set
        {
            VerifyAccess();
            if (ReferenceEquals(_formattingOwner, value))
            {
                return;
            }

            SetFormattingOwnerWithoutNotification(value);
            PublishFormattingOwnerChange();
        }
    }

    /// <summary>Gets or sets the owning editor's interaction state without retaining a constructing editor.</summary>
    internal bool? DocumentInteractionEnabled { get; set; }

    /// <summary>Gets this document.</summary>
    internal override FlowDocument RootDocument => this;

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => _blocks ??= new(this);

    /// <summary>Gets PlainText.</summary>
    internal string PlainText => !HasActiveMutation && _plainText is { } cached ? cached : BuildPlainText();

    /// <summary>Gets or sets the selected length of a clipboard fragment.</summary>
    internal int? FragmentLength { get; set; }

    /// <summary>Gets a value indicating whether the document is enabled: as in WPF, the content of an editor is disabled while the editor does not enable its document.</summary>
    protected override bool IsEnabledCore => base.IsEnabledCore && DocumentInteractionEnabled is not false;

    /// <summary>Finds the formatting source at an insertion position.</summary>
    /// <param name = "segments">The document segments.</param>
    /// <param name = "offset">The text offset.</param>
    /// <returns>The neighboring content segment.</returns>
    internal static DocumentSegment? FindCaretSegment(List<DocumentSegment> segments, int offset)
    {
        DocumentSegment? previous = null;
        foreach (var segment in segments)
        {
            if (segment.Start > offset)
            {
                return previous ?? segment;
            }

            if (!segment.IsParagraphBreak && segment.Start + segment.Text.Length >= offset)
            {
                return segment;
            }

            previous = segment;
        }

        return previous is { IsParagraphBreak: true } && segments.Count > 1 ? segments[^PreviousSegmentOffset] : previous;
    }

    /// <summary>Copies a top level block of a document, with what a function makes of each inline user interface container in it.</summary>
    /// <param name="block">The block.</param>
    /// <param name="cloneEmbedded">Makes the copy of an inline user interface container.</param>
    /// <returns>The copy, which no document holds.</returns>
    internal static Block CloneTopLevelBlock(Block block, Func<InlineUIContainer, InlineUIContainer> cloneEmbedded) => CloneBlock(block, cloneEmbedded);

    /// <summary>Provides CloneInline.</summary>
    /// <param name = "inline">The inline value.</param>
    /// <param name = "text">The text value.</param>
    /// <param name="effectiveFormatting">Whether inherited values become explicit formatting.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The operation result.</returns>
    internal static Inline CloneInline(Inline inline, string? text = null, bool effectiveFormatting = true, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded = null)
    {
        var clone = CloneInlineWithoutSpanChildren(inline, text, effectiveFormatting, cloneEmbedded);
        if (inline is Span span && clone is Span spanClone)
        {
            foreach (var child in span.Inlines)
            {
                spanClone.Inlines.Add(CloneInline(child, effectiveFormatting: effectiveFormatting, cloneEmbedded: cloneEmbedded));
            }
        }

        return clone;
    }

    /// <summary>Commits the formatting source before editor ownership callbacks run.</summary>
    /// <param name="owner">The new formatting source.</param>
    internal void SetFormattingOwnerWithoutNotification(DependencyObject? owner)
    {
        VerifyAccess();
        _formattingOwner = owner;
    }

    /// <summary>Publishes the previously committed formatting source.</summary>
    internal void PublishFormattingOwnerChange()
    {
        var refreshContext = Parent is null;
        var version = refreshContext ? AdvanceContentContextVersion() : LogicalParentVersion;
        RefreshFormattingOwnerContext(refreshContext, version);
    }

    /// <summary>Gets the editor route target without making it a logical parent.</summary>
    /// <returns>The explicit logical parent, or the editor hosting an otherwise unparented document.</returns>
    internal override DependencyObject? GetRoutedEventParent() =>
        Parent is not null ? base.GetRoutedEventParent() : FormattingOwner as RichTextBox;

    /// <summary>Evaluates the enabled state of the document again, after the editor that holds it changed whether it enables the document.</summary>
    internal void RefreshInteractionEnabled() => CoerceValue(IsEnabledProperty);

    /// <summary>Publishes a change of how the document looks that is no edit: the pages and the editor are laid out and painted again, with no undo unit and no text change.</summary>
    internal void PublishPresentationChange()
    {
        InvalidateSnapshot();
        PresentationChanged?.Invoke(this, EventArgs.Empty);
        (Parent as RichTextBox ?? FormattingOwner as RichTextBox)?.InvalidatePresentation();
    }

    /// <summary>Provides NotifyDocumentChanged.</summary>
    internal void NotifyDocumentChanged()
    {
        InvalidateSnapshot();
        CollectTextChanges();
        CompleteNotification();
    }

    /// <summary>Publishes the value of a run edit whose text change and topology the notification of the edit already collected, which captures no topology again.</summary>
    internal void NotifyRecordedRunChange()
    {
        InvalidateSnapshot();
        _recordedGeneration = LayoutGeneration;
        CompleteNotification();
    }

    /// <summary>Publishes a change of the input state of an element of the document, which paints the editor again and leaves the layout, the pages and the text as they are.</summary>
    internal void PublishInputStateChange() => (Parent as RichTextBox ?? FormattingOwner as RichTextBox)?.InvalidateInputState();

    /// <summary>Prevents snapshot reuse while a property change is being published.</summary>
    internal void BeginMutation()
    {
        var recorded = _activeMutations != 0 && _recordedGeneration == LayoutGeneration;
        _activeMutations++;
        InvalidateSnapshot();
        if (recorded)
        {
            _recordedGeneration = LayoutGeneration;
        }
    }

    /// <summary>Discards intermediate snapshots after property publication finishes, and keeps the topology that a run edit with exact spans captured.</summary>
    internal void EndMutation()
    {
        var recorded = _recordedGeneration == LayoutGeneration && _changeSnapshot is not null;
        _activeMutations--;
        InvalidateSnapshot();
        if (!recorded)
        {
            return;
        }

        if (_activeMutations == 0)
        {
            CommitSymbolSnapshot(_changeSnapshot!);
            return;
        }

        _recordedGeneration = LayoutGeneration;
    }

    /// <summary>Provides GetElementPointer.</summary>
    /// <param name = "element">The element value.</param>
    /// <param name = "end">The end value.</param>
    /// <returns>The operation result.</returns>
    internal TextPointer GetElementPointer(TextElement element, bool end)
    {
        var offset = 0;
        foreach (var segment in GetSegments())
        {
            if (!IsDescendant(segment.Element, element))
            {
                continue;
            }

            if (!end)
            {
                return new(this, segment.Start);
            }

            offset = segment.Start + segment.Text.Length;
        }

        return new(this, offset);
    }

    /// <summary>Lists the segments of some top level blocks, which are the segments that a list of all blocks holds for them.</summary>
    /// <param name="firstBlock">The index of the first block.</param>
    /// <param name="blockCount">The number of blocks.</param>
    /// <param name="startOffset">The text offset of the first segment of the first block.</param>
    /// <returns>The segments, with the offsets that they have in the text of the whole document.</returns>
    internal List<DocumentSegment> GetSegments(int firstBlock, int blockCount, int startOffset)
    {
        var segments = new List<DocumentSegment>();
        var offset = startOffset;
        var blocks = Blocks;
        for (var index = firstBlock; index < firstBlock + blockCount; index++)
        {
            AppendBlock(blocks[index], segments, ref offset);
        }

        return segments;
    }

    /// <summary>Provides GetSegments.</summary>
    /// <returns>The operation result.</returns>
    internal List<DocumentSegment> GetSegments()
    {
        var segments = new List<DocumentSegment>();
        var offset = 0;
        AppendBlocks(Blocks, segments, ref offset);
        return segments;
    }

    /// <summary>Inserts an inline at a document position while retaining its owner tree.</summary>
    /// <param name="position">The insertion position.</param>
    /// <param name="inline">The new inline.</param>
    internal void InsertInline(TextPointer position, Inline inline)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(position);
        if (!ReferenceEquals(position.Document, this))
        {
            throw new ArgumentException("The insertion position belongs to another document.", nameof(position));
        }

        position.InsertInline(inline);
    }

    /// <summary>Provides ApplyProperty.</summary>
    /// <param name = "start">The start value.</param>
    /// <param name = "length">The length value.</param>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The formatting assignment.</param>
    internal void ApplyProperty(int start, int length, DependencyProperty property, object? value)
    {
        ValidateRange(start, length);
        ApplyProperty([(start, start + length)], property, value);
    }

    /// <summary>Applies one formatting assignment to several disjoint ranges of the text in one pass over the document.</summary>
    /// <param name = "ranges">The first offset and the offset after the end of each range, in ascending order.</param>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The formatting assignment.</param>
    internal void ApplyProperty(ReadOnlySpan<(int Start, int End)> ranges, DependencyProperty property, object? value)
    {
        ValidateFormattingProperty(property);
        if (property == Block.FlowDirectionProperty)
        {
            ApplyParagraphFlowDirections(ranges, (FlowDirection)value!);
            return;
        }

        var validation = new Run();
        validation.SetValue(property, value);
        var segments = GetSegments();
        BeginChange();
        try
        {
            var first = 0;
            foreach (var segment in segments)
            {
                var segmentEnd = segment.Start + segment.Text.Length;
                while (first < ranges.Length && ranges[first].End <= segment.Start)
                {
                    first++;
                }

                for (var index = first; index < ranges.Length && ranges[index].Start < segmentEnd; index++)
                {
                    ApplyToSegment(segment, Math.Max(ranges[index].Start, segment.Start), Math.Min(ranges[index].End, segmentEnd), property, value);
                }
            }
        }
        finally
        {
            EndChange();
        }
    }

    /// <summary>Provides ReplaceText.</summary>
    /// <param name = "start">The start value.</param>
    /// <param name = "length">The length value.</param>
    /// <param name = "text">The text value.</param>
    /// <param name = "insertionFormatting">The insertionFormatting value.</param>
    internal void ReplaceText(int start, int length, string text, IReadOnlyDictionary<DependencyProperty, object?>? insertionFormatting = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateRange(start, length);
        var segments = GetSegments();
        var fragments = new List<DocumentFragment>();
        AddFragments(segments, 0, start, fragments, retainEmbedded: true);
        var sourceSegment = FindCaretSegment(segments, start);
        var source = sourceSegment?.Element ?? this;
        var inserted = new Run(text);
        source.CopyFormattingTo(inserted);
        if (insertionFormatting is not null)
        {
            foreach (var pair in insertionFormatting)
            {
                inserted.SetValue(pair.Key, pair.Value);
            }
        }

        fragments.Add(new(inserted, text, false, sourceSegment?.Paragraph.TextAlignment ?? TextAlignment.Left));
        AddFragments(segments, start + length, PlainText.Length, fragments, retainEmbedded: true);
        BeginChange();
        try
        {
            Blocks.Clear();
            Rebuild(fragments);
        }
        finally
        {
            EndChange();
        }
    }

    /// <summary>Copies hyphenation, total-fit breaking and the language that selects the patterns, so that a copy breaks lines like the document.</summary>
    /// <param name="target">The copy.</param>
    internal void CopyLineBreakingTo(FlowDocument target)
    {
        target.IsHyphenationEnabled = IsHyphenationEnabled;
        target.IsOptimalParagraphEnabled = IsOptimalParagraphEnabled;
        if (ReadLocalValue(LanguageProperty) == DependencyProperty.UnsetValue)
        {
            return;
        }

        target.Language = Language;
    }

    /// <summary>Creates a document without blocks that has the formatting and the line breaking options of this document.</summary>
    /// <returns>The document, which a copy of the blocks can be added to.</returns>
    internal FlowDocument CreateShell()
    {
        var shell = new FlowDocument { FragmentLength = FragmentLength };
        CopyLocalFormattingTo(shell);
        CopyLineBreakingTo(shell);
        return shell;
    }

    /// <summary>Provides Clone.</summary>
    /// <returns>The operation result.</returns>
    internal FlowDocument Clone()
    {
        _cloneCount++;
        var clone = CreateShell();
        foreach (var block in Blocks)
        {
            clone.Blocks.Add(CloneBlock(block, container => CaptureEmbeddedInline(container, clone)));
        }

        return clone;
    }

    /// <summary>Starts a clone whose blocks will be added in document order by the paginator.</summary>
    /// <returns>The copy before adding any blocks.</returns>
    internal FlowDocument BeginPaginationCopy()
    {
        _cloneCount++;
        return CreateShell();
    }

    /// <summary>Extracts formatted selected content for clipboard serialization.</summary>
    /// <param name="start">The first selected UTF-16 offset.</param>
    /// <param name="length">The selected UTF-16 length.</param>
    /// <param name="preserveLists">Whether complete lists should retain their element structure.</param>
    /// <returns>The independent document fragment.</returns>
    internal FlowDocument ExtractRange(int start, int length, bool preserveLists = false)
    {
        ValidateRange(start, length);
        if (start == 0 && length == PlainText.Length && (HasRetainedPhysicalContent(this) || (preserveLists && HasListContent(this))))
        {
            var retained = Clone();
            retained.FragmentLength = length;
            return retained;
        }

        if (preserveLists && length > 0 && HasListContent(this) && ExtractStructuredRange(start, length) is { } structured)
        {
            return structured;
        }

        var fragments = new List<DocumentFragment>();
        AddFragments(GetSegments(), start, start + length, fragments);
        var document = new FlowDocument();
        CopyFormattingTo(document);
        document.Rebuild(fragments);
        document.FragmentLength = length;
        return document;
    }

    /// <summary>Replaces selected content with an independently formatted document fragment.</summary>
    /// <param name="start">The first selected UTF-16 offset.</param>
    /// <param name="length">The selected UTF-16 length.</param>
    /// <param name="fragment">The content to insert.</param>
    /// <returns>The inserted UTF-16 length.</returns>
    internal int ReplaceDocument(int start, int length, FlowDocument fragment)
    {
        ArgumentNullException.ThrowIfNull(fragment);
        ValidateRange(start, length);
        var insertedLength = fragment.FragmentLength ?? fragment.PlainText.Length;
        fragment.ValidateRange(0, insertedLength);
        if (start == 0 && length == PlainText.Length)
        {
            ReplaceCompleteDocument(fragment);
            return insertedLength;
        }

        var merged = TryMergeFragment(start, length, fragment, insertedLength);
        if (merged >= 0)
        {
            return merged;
        }

        return length > 0 && HasBlockStructure && EndsHaveDifferentParents(start, start + length)
            ? ReplaceAcrossParents(start, length, fragment, insertedLength)
            : ReplaceFlat(start, length, fragment, insertedLength);
    }

    /// <summary>Provides BeginChange.</summary>
    internal void BeginChange() => _changeDepth++;

    /// <summary>Provides EndChange.</summary>
    internal void EndChange()
    {
        _changeDepth--;
        if (_changeDepth != 0 || !_changePending)
        {
            return;
        }

        if (HasOnlyRecordedChanges)
        {
            NotifyRecordedChanges();
            return;
        }

        NotifyDocumentChanged();
    }

    /// <summary>Provides IsDescendant.</summary>
    /// <param name = "child">The child value.</param>
    /// <param name = "ancestor">The ancestor value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsDescendant(TextElement child, TextElement ancestor)
    {
        for (TextElement? item = child; item is not null; item = item.Parent as TextElement)
        {
            if (ReferenceEquals(item, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Copies the baseline alignment of an inline when it was set on it.</summary>
    /// <param name="source">The original inline.</param>
    /// <param name="target">Its copy.</param>
    private static void CopyBaseline(Inline source, Inline target)
    {
        if (!source.HasLocalValue(Inline.BaselineAlignmentProperty))
        {
            return;
        }

        target.BaselineAlignment = source.BaselineAlignment;
    }

    /// <summary>Copies retained physical shells without materializing their effective Text caches.</summary>
    /// <param name="inline">The original shell.</param>
    /// <param name="clone">The independent shell.</param>
    /// <param name="text">An explicit text-only selection, if any.</param>
    /// <param name="effectiveFormatting">Whether inherited formatting becomes explicit.</param>
    /// <param name="cloneEmbedded">The embedded-object snapshot strategy.</param>
    private static void ClonePhysicalChildren(Inline inline, Inline clone, string? text, bool effectiveFormatting, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        if (text is not null || inline is not Run { EditingSplitChild: { } physicalChild } || clone is not Run physicalClone)
        {
            return;
        }

        physicalClone.AttachClonedPhysicalChild((Run)CloneInline(physicalChild, effectiveFormatting: effectiveFormatting, cloneEmbedded: cloneEmbedded));
    }

    /// <summary>Finds block structure that the plain paragraphs of a copy cannot hold in a document subtree: a list, a table or a block container.</summary>
    /// <param name="element">The subtree root.</param>
    /// <returns>Whether the subtree contains such a block.</returns>
    private static bool HasListContent(TextElement element)
    {
        if (element is List or Table or BlockUIContainer)
        {
            return true;
        }

        foreach (var child in element.Children)
        {
            if (HasListContent(child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Identifies physical nested shells that a complete-fragment copy must retain.</summary>
    /// <param name="element">The physical subtree.</param>
    /// <returns>Whether this subtree contains an interrupted Run split.</returns>
    private static bool HasRetainedPhysicalContent(TextElement element)
    {
        if (element is Run { EditingSplitChild: not null })
        {
            return true;
        }

        foreach (var child in element.Children)
        {
            if (HasRetainedPhysicalContent(child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Copies an inline while leaving a span's children for its caller.</summary>
    /// <param name="inline">The source.</param>
    /// <param name="text">Optional replacement text.</param>
    /// <param name="effectiveFormatting">Whether to materialize inherited formatting.</param>
    /// <param name="cloneEmbedded">The embedded element snapshot strategy.</param>
    /// <returns>The independent inline.</returns>
    private static Inline CloneInlineWithoutSpanChildren(Inline inline, string? text, bool effectiveFormatting, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        // The effective formatting that is copied includes the values of the theme styles, which elements take when they are initialized.
        inline.CompleteInitialization();
        Inline clone = inline switch
        {
            Run run => new Run(text ?? run.PhysicalText),
            LineBreak => new LineBreak(),
            InlineUIContainer container => cloneEmbedded is null ? CloneEmbeddedInline(container) : cloneEmbedded(container),
            Hyperlink link => new Hyperlink
            {
                NavigateUri = link.NavigateUri
            },
            Bold => new Bold(),
            Italic => new Italic(),
            Underline => new Underline(),
            Span => new Span(),
            Floater floater => CloneFloater(floater, cloneEmbedded),
            Figure figure => CloneFigure(figure, cloneEmbedded),
            _ => throw new NotSupportedException("The inline type is not supported."),
        };
        clone.CompleteInitialization();
        CopyBaseline(inline, clone);
        if (effectiveFormatting)
        {
            inline.CopyFormattingTo(clone);
        }
        else
        {
            inline.CopyLocalFormattingTo(clone);
        }

        if (inline is Hyperlink originalLink && clone is Hyperlink clonedLink)
        {
            originalLink.CopyNavigationTo(clonedLink);
        }

        ClonePhysicalChildren(inline, clone, text, effectiveFormatting, cloneEmbedded);
        return clone;
    }

    /// <summary>Provides CloneBlock.</summary>
    /// <param name = "block">The block value.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The operation result.</returns>
    private static Block CloneBlock(Block block, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded = null)
    {
        Block clone;
        if (block is Paragraph paragraph)
        {
            var copy = new Paragraph();
            foreach (var inline in paragraph.Inlines)
            {
                copy.Inlines.Add(CloneInline(inline, effectiveFormatting: false, cloneEmbedded: cloneEmbedded));
            }

            clone = copy;
        }
        else if (block is Section section)
        {
            var copy = new Section();
            foreach (var child in section.Blocks)
            {
                copy.Blocks.Add(CloneBlock(child, cloneEmbedded));
            }

            clone = copy;
        }
        else
        {
            clone = CloneContainerBlock(block, cloneEmbedded) ?? throw new NotSupportedException("The block type is not supported.");
        }

        block.CopyLocalFormattingTo(clone);
        CopyBlockProperties(block, clone);
        if (block.HasLocalValue(Block.TextAlignmentProperty))
        {
            clone.TextAlignment = block.TextAlignment;
        }

        return clone;
    }

    /// <summary>Clones the contents and list-specific properties of a list.</summary>
    /// <param name="list">The original list.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The independent list.</returns>
    private static List CloneList(List list, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        var copy = new List();
        CopyLocalProperties(list, copy, [List.MarkerStyleProperty, List.MarkerOffsetProperty, List.StartIndexProperty]);
        foreach (var item in list.ListItems)
        {
            var itemCopy = new ListItem();
            item.CopyLocalFormattingTo(itemCopy);
            CopyLocalProperties(
                item,
                itemCopy,
                [ListItem.BorderBrushProperty, ListItem.BorderThicknessProperty, ListItem.FlowDirectionProperty,
                 ListItem.LineHeightProperty, ListItem.LineStackingStrategyProperty, ListItem.MarginProperty,
                 ListItem.PaddingProperty, ListItem.TextAlignmentProperty]);
            foreach (var child in item.Blocks)
            {
                itemCopy.Blocks.Add(CloneBlock(child, cloneEmbedded));
            }

            copy.ListItems.Add(itemCopy);
        }

        return copy;
    }

    /// <summary>Copies explicit properties belonging to a list or list item.</summary>
    /// <param name="source">The original element.</param>
    /// <param name="target">The independent element.</param>
    /// <param name="properties">The list-specific properties to copy.</param>
    private static void CopyLocalProperties(TextElement source, TextElement target, DependencyProperty[] properties)
    {
        foreach (var property in properties)
        {
            if (source.HasLocalValue(property))
            {
                target.SetValue(property, source.GetValue(property));
            }
        }
    }

    /// <summary>Provides AppendBlocks.</summary>
    /// <param name = "blocks">The blocks value.</param>
    /// <param name = "segments">The segments value.</param>
    /// <param name = "offset">The offset value.</param>
    private static void AppendBlocks(BlockCollection blocks, List<DocumentSegment> segments, ref int offset)
    {
        foreach (var block in blocks)
        {
            AppendBlock(block, segments, ref offset);
        }
    }

    /// <summary>Lists the segments of one top level block and of the blocks inside it.</summary>
    /// <param name="block">The block.</param>
    /// <param name="segments">The list that receives the segments.</param>
    /// <param name="offset">The offset of the first segment, which receives the offset after the last one.</param>
    private static void AppendBlock(Block block, List<DocumentSegment> segments, ref int offset)
    {
        if (block is Paragraph paragraph)
        {
            AppendInlines(paragraph.Inlines, paragraph, segments, ref offset);
            segments.Add(new(paragraph, paragraph, offset, "\r\n", true));
            offset += ParagraphSeparator.Length;
        }
        else if (block is Section section)
        {
            AppendBlocks(section.Blocks, segments, ref offset);
        }
        else if (block is List list)
        {
            foreach (var item in list.ListItems)
            {
                AppendBlocks(item.Blocks, segments, ref offset);
            }
        }
        else
        {
            AppendContainerBlocks(block, segments, ref offset);
        }
    }

    /// <summary>Provides AppendInlines.</summary>
    /// <param name = "inlines">The inlines value.</param>
    /// <param name = "paragraph">The paragraph value.</param>
    /// <param name = "segments">The segments value.</param>
    /// <param name = "offset">The offset value.</param>
    private static void AppendInlines(IEnumerable<Inline> inlines, Paragraph paragraph, List<DocumentSegment> segments, ref int offset)
    {
        foreach (var inline in inlines)
        {
            if (inline is Span span)
            {
                AppendInlines(span.Inlines, paragraph, segments, ref offset);
                continue;
            }

            if (inline is AnchoredBlock anchored)
            {
                segments.Add(new(anchored, paragraph, offset, string.Empty, false));
                AppendBlocks(anchored.Blocks, segments, ref offset);
                continue;
            }

            var text = inline switch
            {
                Run run => run.PhysicalText,
                LineBreak => "\r\n",
                InlineUIContainer => "\uFFFC",
                _ => string.Empty
            };
            segments.Add(new(inline, paragraph, offset, text, false));
            offset += text.Length;
            if (inline is Run { EditingSplitChild: { } child })
            {
                AppendInlines([child], paragraph, segments, ref offset);
            }
        }
    }

    /// <summary>Applies a formatting assignment to the part of a segment of the text between two offsets.</summary>
    /// <param name = "segment">The segment.</param>
    /// <param name = "from">The first offset of the part.</param>
    /// <param name = "to">The offset after the part.</param>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The formatting assignment.</param>
    private static void ApplyToSegment(DocumentSegment segment, int from, int to, DependencyProperty property, object? value)
    {
        if (from >= to)
        {
            return;
        }

        if (property == Block.TextAlignmentProperty)
        {
            segment.Paragraph.SetValue(property, value);
        }
        else if (segment.Element is Run run)
        {
            var selected = SplitRun(run, from - segment.Start, to - from);
            selected.SetValue(property, value);
        }
        else if (!segment.IsParagraphBreak)
        {
            segment.Element.SetValue(property, value);
        }
    }

    /// <summary>Checks that a property is one that text formatting applies.</summary>
    /// <param name = "property">The property.</param>
    private static void ValidateFormattingProperty(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (!IsEditorFormattingProperty(property) && property != Block.TextAlignmentProperty && property != Block.FlowDirectionProperty)
        {
            throw new ArgumentException("The property is not supported text formatting.", nameof(property));
        }
    }

    /// <summary>Provides SplitRun.</summary>
    /// <param name = "run">The run value.</param>
    /// <param name = "start">The start value.</param>
    /// <param name = "length">The length value.</param>
    /// <returns>The operation result.</returns>
    private static Run SplitRun(Run run, int start, int length)
    {
        if (start == 0 && length == run.PhysicalText.Length)
        {
            return run;
        }

        var collection = run.Parent switch
        {
            Paragraph paragraph => paragraph.Inlines,
            Span span => span.Inlines,
            _ => throw new InvalidOperationException("The run has no inline owner.")
        };
        var index = collection.IndexOf(run);
        var selected = (Run)CloneInline(run, run.PhysicalText.Substring(start, length), false);
        var before = run.PhysicalText[..start];
        var after = run.PhysicalText[(start + length)..];
        var beforeRun = CloneInline(run, before, false);
        var afterRun = CloneInline(run, after, false);
        collection.RemoveAt(index);
        if (before.Length > 0)
        {
            collection.Insert(index, beforeRun);
            index++;
        }

        collection.Insert(index, selected);
        index++;
        if (after.Length > 0)
        {
            collection.Insert(index, afterRun);
        }

        return selected;
    }

    /// <summary>Retains a fragment's navigation around text or embedded content.</summary>
    /// <param name="fragment">The source fragment.</param>
    /// <param name="inline">The cloned content.</param>
    /// <returns>The content with its navigation wrapper.</returns>
    private static Inline WrapFragmentLink(DocumentFragment fragment, Inline inline)
    {
        if (fragment.Link is not { } link)
        {
            return inline;
        }

        var hyperlink = new Hyperlink(inline);
        link.CopyNavigationTo(hyperlink);
        return hyperlink;
    }

    /// <summary>Provides AddFragments.</summary>
    /// <param name = "segments">The segments value.</param>
    /// <param name = "start">The start value.</param>
    /// <param name = "end">The end value.</param>
    /// <param name = "fragments">The fragments value.</param>
    /// <param name="retainEmbedded">Whether edits retain existing embedded-object identity.</param>
    private static void AddFragments(List<DocumentSegment> segments, int start, int end, List<DocumentFragment> fragments, bool retainEmbedded = false)
    {
        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (segment.Element is AnchoredBlock anchored && TryAddAnchored(segments, ref index, anchored, start, end, fragments))
            {
                continue;
            }

            var from = Math.Max(start, segment.Start);
            var to = Math.Min(end, segment.Start + segment.Text.Length);
            if (from < to)
            {
                var text = segment.Text.Substring(from - segment.Start, to - from);
                var snapshot = SnapshotFragmentElement(segment.Element, text, retainEmbedded);
                Hyperlink? link = null;
                for (var ancestor = segment.Element.Parent as TextElement; ancestor is not null; ancestor = ancestor.Parent as TextElement)
                {
                    if (ancestor is Hyperlink hyperlink)
                    {
                        link = hyperlink;
                        break;
                    }
                }

                fragments.Add(new(snapshot, text, segment.IsParagraphBreak, segment.Paragraph.TextAlignment, link, CaptureRetainedEmbeddedFormatting(snapshot, retainEmbedded)));
            }
        }
    }

    /// <summary>Turns a block container into the inline container that stands for its embedded object position in a flat copy.</summary>
    /// <param name="block">The block container.</param>
    /// <param name="retainEmbedded">Whether the new container keeps the element of the block.</param>
    /// <returns>The inline container, which holds the element or an independent copy of it.</returns>
    private static InlineUIContainer FlattenBlockContainer(BlockUIContainer block, bool retainEmbedded)
    {
        if (block.Child is not { } child)
        {
            return new();
        }

        return retainEmbedded ? new(child) : new(EmbeddedElementPayload.Capture(child).CreateElement());
    }

    /// <summary>Retains live embedded ownership during edits or copies independent fragment content.</summary>
    /// <param name="element">The selected text element.</param>
    /// <param name="text">The selected text.</param>
    /// <param name="retainEmbedded">Whether existing embedded identity must remain live.</param>
    /// <returns>The retained or independently copied fragment element.</returns>
    private static TextElement SnapshotFragmentElement(TextElement element, string text, bool retainEmbedded)
    {
        if (element is BlockUIContainer block)
        {
            return FlattenBlockContainer(block, retainEmbedded);
        }

        if (retainEmbedded && element is InlineUIContainer)
        {
            return element;
        }

        TextElement snapshot = element is Inline inline ? CloneInline(inline, text) : new Paragraph();
        element.CopyFormattingTo(snapshot);
        return snapshot;
    }

    /// <summary>Replaces a complete document with an independent physical fragment.</summary>
    /// <param name="fragment">The parsed fragment whose empty and terminal paragraph structure is authoritative.</param>
    private void ReplaceCompleteDocument(FlowDocument fragment)
    {
        BeginChange();
        try
        {
            Blocks.Clear();
            foreach (var block in fragment.Blocks)
            {
                var clone = CloneBlock(block);
                block.CopyFormattingTo(clone);
                Blocks.Add(clone);
            }
        }
        finally
        {
            EndChange();
        }
    }

    /// <summary>Builds current text and retains it only outside mutation callbacks.</summary>
    /// <returns>The text of the current document segments.</returns>
    private string BuildPlainText()
    {
        _plainTextBuildCount++;
        var generation = LayoutGeneration;
        var text = new System.Text.StringBuilder();
        foreach (var segment in GetSegments())
        {
            _ = text.Append(segment.Text);
        }

        var snapshot = text.ToString();
        if (!HasActiveMutation && generation == LayoutGeneration)
        {
            _plainText = snapshot;
        }

        return snapshot;
    }

    /// <summary>Discards text and advances the generation before readers receive a change.</summary>
    private void InvalidateSnapshot()
    {
        _plainText = null;
        _symbolSnapshot = null;
        LayoutGeneration++;
    }

    /// <summary>Provides Rebuild.</summary>
    /// <param name = "fragments">The fragments value.</param>
    private void Rebuild(List<DocumentFragment> fragments)
    {
        Paragraph? paragraph = null;
        foreach (var fragment in fragments)
        {
            paragraph ??= CreateParagraph(fragment.Alignment);
            if (fragment.IsParagraphBreak)
            {
                paragraph = null;
                continue;
            }

            if (fragment.Element is InlineUIContainer container)
            {
                fragment.EmbeddedFormatting?.CopyFormattingTo(container);
                DetachEmbeddedInline(container);
                paragraph.Inlines.Add(WrapFragmentLink(fragment, container));
                continue;
            }

            if (fragment.Element is AnchoredBlock anchoredBlock)
            {
                paragraph.Inlines.Add(anchoredBlock);
                continue;
            }

            if (fragment.Element is LineBreak)
            {
                paragraph.Inlines.Add(WrapFragmentLink(fragment, CloneInline((Inline)fragment.Element)));
                continue;
            }

            paragraph = AppendTextFragment(fragment, paragraph);
        }

        if (Blocks.Count > 0)
        {
            return;
        }

        Blocks.Add(new Paragraph());
    }

    /// <summary>Appends formatted text and creates paragraphs for inserted newlines.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "fragment">The fragment.</param>
    /// <param name = "paragraph">The paragraph.</param>
    private Paragraph AppendTextFragment(DocumentFragment fragment, Paragraph paragraph)
    {
        var lines = fragment.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
            {
                paragraph = CreateParagraph(fragment.Alignment);
            }

            if (lines[index].Length == 0)
            {
                continue;
            }

            var run = new Run(lines[index]);
            fragment.Element.CopyFormattingTo(run);
            paragraph.Inlines.Add(WrapFragmentLink(fragment, run));
        }

        return paragraph;
    }

    /// <summary>Provides CreateParagraph.</summary>
    /// <param name = "alignment">The alignment.</param>
    /// <returns>The operation result.</returns>
    private Paragraph CreateParagraph(TextAlignment alignment)
    {
        var paragraph = new Paragraph
        {
            TextAlignment = alignment
        };
        Blocks.Add(paragraph);
        return paragraph;
    }

    /// <summary>Provides ValidateRange.</summary>
    /// <param name = "start">The start value.</param>
    /// <param name = "length">The length value.</param>
    private void ValidateRange(int start, int length)
    {
        VerifyAccess();
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(start, PlainText.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, PlainText.Length - start);
    }

    /// <summary>Completes independent context and formatting phases for the captured source.</summary>
    /// <param name="refreshContext">Whether the document fallback source is active.</param>
    /// <param name="version">The source revision captured before callbacks.</param>
    private void RefreshFormattingOwnerContext(bool refreshContext, ulong version)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        if (refreshContext)
        {
            try
            {
                RefreshContentContext();
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        if (LogicalParentVersion == version)
        {
            try
            {
                RefreshDocumentPresentation();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Provides DocumentSegment.</summary>
    /// <param name = "Element">The Element value.</param>
    /// <param name = "Paragraph">The Paragraph value.</param>
    /// <param name = "Start">The Start value.</param>
    /// <param name = "Text">The Text value.</param>
    /// <param name = "IsParagraphBreak">The IsParagraphBreak value.</param>
    internal sealed record DocumentSegment(TextElement Element, Paragraph Paragraph, int Start, string Text, bool IsParagraphBreak);

    /// <summary>Provides DocumentFragment.</summary>
    /// <param name = "Element">The Element value.</param>
    /// <param name = "Text">The Text value.</param>
    /// <param name = "IsParagraphBreak">The IsParagraphBreak value.</param>
    /// <param name = "Alignment">The Alignment value.</param>
    /// <param name = "Link">The Link.</param>
    /// <param name="EmbeddedFormatting">The effective formatting retained when moving a live inline.</param>
    private sealed record DocumentFragment(TextElement Element, string Text, bool IsParagraphBreak, TextAlignment Alignment, Hyperlink? Link = null, InlineUIContainer? EmbeddedFormatting = null);
}

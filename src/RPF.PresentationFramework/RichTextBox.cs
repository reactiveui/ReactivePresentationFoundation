// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Edits a flow document with formatted selections and Unicode-safe navigation.</summary>
[Localizability(LocalizationCategory.Inherit)]
[Markup.ContentProperty(nameof(Document))]
public partial class RichTextBox : Primitives.TextBoxBase
{
    /// <summary>Identifies whether hosted document elements accept interaction.</summary>
    public static readonly DependencyProperty IsDocumentEnabledProperty = DependencyProperty.Register(nameof(IsDocumentEnabled), typeof(bool), typeof(RichTextBox), new(false));

    /// <summary>Stores undo document snapshots.</summary>
    private readonly StateStack _undo = new();

    /// <summary>Stores redo document snapshots.</summary>
    private readonly StateStack _redo = new();

    /// <summary>Stands for the typing formatting of every editor state that was captured while no formatting is pending, which no one changes.</summary>
    private readonly Dictionary<DependencyProperty, object?> _noTypingFormatting = [];

    /// <summary>Whether the page padding of the document is being set for the caret, which is not an edit and records no undo.</summary>
    private bool _applyingPagePadding;

    /// <summary>Stores the active document.</summary>
    private Documents.FlowDocument _document;

    /// <summary>Distinguishes nested document replacements.</summary>
    private long _documentAttachmentVersion;

    /// <summary>Stores the attachment-specific document observer.</summary>
    private EventHandler _documentChangedHandler;

    /// <summary>Retains native notification subscriptions stranded by nested detachment replacements.</summary>
    private Dictionary<Documents.FlowDocument, (long Version, EventHandler Handler)>? _strandedDocumentHandlers;

    /// <summary>Stores the active selection.</summary>
    private Documents.TextSelection _selection;

    /// <summary>Stores the document before its next change.</summary>
    private EditorState _previous;

    /// <summary>Stores the state that stands for the document of an editor that remembers no history.</summary>
    private EditorState? _unrecordedState;

    /// <summary>Stores the plain text without the final paragraph break that was read last, which stays valid while the content of the document stays the same.</summary>
    private string? _textCache;

    /// <summary>Stores the document whose plain text <see cref="_textCache"/> holds.</summary>
    private Documents.FlowDocument? _textCacheDocument;

    /// <summary>Stores the generation of the content that <see cref="_textCache"/> holds.</summary>
    private long _textCacheGeneration;

    /// <summary>Stores the active selection endpoint.</summary>
    private int _caret;

    /// <summary>Stores the fixed selection endpoint.</summary>
    private int _anchor;

    /// <summary>Stores the gravity of the active selection endpoint, which picks the run that takes text typed at a run boundary.</summary>
    private Documents.LogicalDirection _caretDirection;

    /// <summary>Retains directional endpoints during internal selection updates.</summary>
    private bool _movingSelection;

    /// <summary>Preserves explicit typing formatting while inserting text.</summary>
    private bool _editingSelection;

    /// <summary>Suppresses the internal restoration of selection after an append.</summary>
    private bool _restoringAppendSelection;

    /// <summary>Tracks the document created implicitly for an empty editor.</summary>
    private bool _implicitDocument;

    /// <summary>Initializes text chrome defaults.</summary>
    static RichTextBox()
    {
        AcceptsReturnProperty.OverrideMetadata(typeof(RichTextBox), new FrameworkPropertyMetadata(true));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RichTextBox), new FrameworkPropertyMetadata(typeof(RichTextBox)));
        RegisterFormattingCommands();
        RegisterColumnResizeCursor(typeof(RichTextBox));
    }

    /// <summary>Initializes a new instance of the <see cref="RichTextBox"/> class.</summary>
    public RichTextBox()
        : this(null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RichTextBox"/> class.</summary>
    /// <param name="document">The document to edit, or null for an implicit empty document.</param>
    [SuppressMessage(
        "Safety",
        "SST2403",
        Justification = "Establishes the document context after RichTextBox callback-visible state is initialized; delaying ownership until a getter leaves materialized document values stale.")]
    public RichTextBox(Documents.FlowDocument? document)
    {
        _implicitDocument = document is null;
        _document = document ?? new(new Documents.Paragraph());
        ReserveDocument(_document);
        try
        {
            _selection = new(_document.ContentStart, _document.ContentStart);
            _previous = Snapshot(_document, 0, 0, 0, []);
        }
        catch
        {
            if (ReferenceEquals(_document.EditorOwner, this))
            {
                _document.EditorOwner = null;
            }

            throw;
        }

        _document.TrackTextChanges();
        _documentChangedHandler = (sender, args) => DocumentChanged(sender, 0, args);
        _document.Changed += _documentChangedHandler;
        _selection.Changed += HandleSelectionChanged;
        _document.DocumentInteractionEnabled = false;
        _document.SetFormattingOwnerWithoutNotification(this);
        _document.RefreshInteractionEnabled();
        var attachedDocument = _document;
        AddLogicalChildIfCurrent(attachedDocument, () => _documentAttachmentVersion == 0 && ReferenceEquals(_document, attachedDocument));
    }

    /// <summary>Gets or sets the edited document.</summary>
    public Documents.FlowDocument Document
    {
        get => _layoutSource?.Document ?? _document;

        set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, _document))
            {
                return;
            }

            AttachDocument(value);
        }
    }

    /// <summary>Gets the formatted selection.</summary>
    public Documents.TextSelection Selection => _selection;

    /// <summary>Gets or sets the insertion position.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Documents.TextPointer CaretPosition
    {
        get => Selection.IsEmpty
            ? Selection.Start.GetPositionAtOffset(0, Selection.Start.LogicalDirection)!
            : ActiveSelectionEndpoint.GetPositionAtOffset(0, _caretDirection)!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!ReferenceEquals(value.Document, Document))
            {
                throw new ArgumentException("The pointer belongs to a different document.", nameof(value));
            }

            VerifyAccess();
            Selection.TypingFormatting.Clear();
            Selection.Select(value, value);
        }
    }

    /// <summary>Gets or sets whether hosted document elements accept interaction.</summary>
    public bool IsDocumentEnabled { get => (bool?)GetValue(IsDocumentEnabledProperty) ?? false; set => SetValue(IsDocumentEnabledProperty, value); }

    /// <summary>Gets a value indicating whether the editor remembers its document for undo and redo; the hidden editor of a pagination, which no one edits, does not.</summary>
    internal bool RecordsHistory { get; init; } = true;

    /// <summary>Gets whether a document edit can be undone.</summary>
    internal override bool CanUndoCore => _undo.Count > 0;

    /// <summary>Gets whether an undone document edit can be restored.</summary>
    internal override bool CanRedoCore => _redo.Count > 0;

    /// <summary>Gets whether any text is selected.</summary>
    internal override bool HasSelectionCore => SelectedLength > 0;

    /// <summary>Gets the plain-text document representation.</summary>
    internal string Text
    {
        get
        {
            var document = Document;
            var generation = document.LayoutGeneration;
            if (ReferenceEquals(_textCacheDocument, document) && _textCacheGeneration == generation && !document.HasActiveMutation && _textCache is { } cached)
            {
                return cached;
            }

            var text = TrimFinalParagraphBreak(document.PlainText);
            RememberText(document, generation, text);
            return text;
        }
    }

    /// <summary>Gets the length of the plain-text document representation, which the text itself is not built for.</summary>
    internal int TextLength => TextElementBoundary.TextLength(Document.GetSymbolSnapshot());

    /// <summary>Gets the first selected UTF-16 offset.</summary>
    internal int SelectedStart => Selection.Start.Utf16Offset;

    /// <summary>Gets the selected UTF-16 length.</summary>
    internal int SelectedLength => Selection.End.Utf16Offset - Selection.Start.Utf16Offset;

    /// <summary>Gets the active UTF-16 endpoint.</summary>
    internal int CaretOffset => _caret >= SelectedStart && _caret <= SelectedStart + SelectedLength ? _caret : Selection.End.Utf16Offset;

    /// <summary>Gets whether the editor supplied its own default document.</summary>
    internal bool UsesImplicitDocument => _implicitDocument;

    /// <summary>Gets the document exposed through the editor's logical content model.</summary>
#nullable disable annotations
    protected internal override IEnumerator LogicalChildren
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return new object[] { _document }.GetEnumerator();
        }
    }

    /// <summary>Removes all recorded edits.</summary>
    public void ClearUndo()
    {
        _undo.Clear();
        _redo.Clear();
    }

    /// <summary>Determines whether the document contains content requiring serialization.</summary>
    /// <returns>Whether the document should be serialized.</returns>
    public bool ShouldSerializeDocument()
    {
        if (!_implicitDocument)
        {
            return true;
        }

        if (Document.Blocks.Count == 0)
        {
            return false;
        }

        if (Document.Blocks.Count > 1 || Document.Blocks[0] is not Documents.Paragraph paragraph)
        {
            return true;
        }

        if (paragraph.Inlines.Count == 0)
        {
            return false;
        }

        return paragraph.Inlines.Count > 1 || paragraph.Inlines[0] is not Documents.Run run || run.Text.Length > 0;
    }

    /// <inheritdoc/>
    internal override bool PrepareContextMenuAt(Point position)
    {
        var offset = HitTestOffset(position);
        if (offset >= SelectedStart && offset < SelectedStart + SelectedLength)
        {
            return true;
        }

        if (IsReadOnly)
        {
            return false;
        }

        MoveCaret(offset, false);
        return false;
    }

    /// <summary>Selects the entire document.</summary>
    internal override void SelectAllCore()
    {
        Selection.TypingFormatting.Clear();
        _anchor = 0;
        _caret = TextLength;
        _movingSelection = true;
        try
        {
            Selection.Select(Document.ContentStart, Document.ContentEnd);
        }
        finally
        {
            _movingSelection = false;
        }

        InvalidateContent();
    }

    /// <summary>Appends unformatted text at the end of the document.</summary>
    /// <param name="text">The appended text.</param>
    internal override void AppendTextCore(string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        using var changeBlock = DeclareChangeBlock();
        var attachmentVersion = _documentAttachmentVersion;
        var start = SelectedStart;
        var length = SelectedLength;
        var anchor = _anchor;
        var caret = _caret;
        var insertion = GetAppendInsertion();
        if (text.Contains('\r') || text.Contains('\n'))
        {
            VerifyAppendSplitTypes(insertion);
        }

        _previous = Capture();
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return;
        }

        InsertAppendedText(text, insertion);
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return;
        }

        _restoringAppendSelection = true;
        try
        {
            SelectOffsets(start, length, true);
        }
        finally
        {
            _restoringAppendSelection = false;
        }

        _anchor = anchor;
        _caret = caret;
        _previous = Capture();
    }

    /// <summary>Copies selected text and formatted representations to the clipboard.</summary>
    internal override void CopyCore()
    {
        if (SelectedLength == 0 || CreateCopyData() is not { } data)
        {
            return;
        }

        _ = TextEditorClipboard.TrySetData(data);
    }

    /// <summary>Copies and removes selected text when editing is enabled.</summary>
    internal override void CutCore()
    {
        if (IsReadOnly || SelectedLength == 0)
        {
            return;
        }

        if (CreateCopyData() is not { } data)
        {
            return;
        }

        if (!TextEditorClipboard.TrySetData(data))
        {
            return;
        }

        ReplaceSelection(string.Empty);
    }

    /// <summary>Inserts the most expressive supported clipboard representation.</summary>
    internal override void PasteCore()
    {
        if (IsReadOnly || IsTableCellRangeSelected)
        {
            return;
        }

        var data = Clipboard.GetDataObject();
        if (data is null)
        {
            return;
        }

        DataObjectPastingEventArgs pasting;
        try
        {
            pasting = new(data, false, Documents.RichDocumentFormats.GetPasteApplyFormat(data, true));
        }
        catch (ArgumentException)
        {
            // Nothing recognizable is on the clipboard, or it changed while the event was prepared.
            return;
        }

        RaiseEvent(pasting);
        if (pasting.CommandCancelled)
        {
            return;
        }

        var format = pasting.FormatToApply;
        if (format != DataFormats.UnicodeText && format != DataFormats.Text && TryPasteFormatted(pasting.DataObject, format, true))
        {
            return;
        }

        PasteText(pasting.DataObject);
    }

    /// <summary>Restores the preceding formatted document snapshot.</summary>
    /// <returns>Whether an edit was undone.</returns>
    internal override bool UndoCore() => RestoreHistory(_undo, _redo);

    /// <summary>Restores the next formatted document snapshot.</summary>
    /// <returns>Whether an edit was restored.</returns>
    internal override bool RedoCore() => RestoreHistory(_redo, _undo);

    /// <summary>Lays the content out and paints it again after a change of how the document looks that is no edit of it.</summary>
    internal void InvalidatePresentation()
    {
        if (_document is { HasActiveMutation: true })
        {
            InvalidateRichLayoutKeepingEditBase();
        }
        else
        {
            InvalidateRichLayout();
        }

        InvalidateContentMeasure();
        InvalidateContent();
    }

    /// <summary>Paints the content again after a change of the input state of the document, such as the pointer entering an element, which changes no layout.</summary>
    internal void InvalidateInputState()
    {
        InvalidateRenderOnly();
        _view?.InvalidateRenderOnly();
    }

    /// <summary>Selects a range without splitting a text element.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="length">The UTF-16 length.</param>
    /// <param name="preserveTypingFormatting">Whether an insertion retains pending formatting.</param>
    /// <param name="direction">The gravity of the caret when the selection is empty.</param>
    internal void SelectOffsets(int start, int length, bool preserveTypingFormatting = false, Documents.LogicalDirection direction = Documents.LogicalDirection.Backward)
    {
        VerifyAccess();
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        if (!preserveTypingFormatting)
        {
            Selection.TypingFormatting.Clear();
        }

        _anchor = Boundary(Math.Min(start, TextLength), false);
        _caret = length == 0 ? _anchor : Boundary((int)Math.Min((long)start + length, TextLength), true);
        _caretDirection = length == 0 ? direction : Documents.LogicalDirection.Backward;
        UpdateSelection();
        InvalidateContent();
    }

    /// <summary>Moves the active endpoint and optionally extends selection.</summary>
    /// <param name="position">The target UTF-16 offset.</param>
    /// <param name="extend">Whether to retain the selection anchor.</param>
    /// <param name="direction">The gravity of the caret when the selection ends up empty.</param>
    internal void MoveCaret(int position, bool extend, Documents.LogicalDirection direction = Documents.LogicalDirection.Backward)
    {
        Selection.TypingFormatting.Clear();
        if (_anchor < SelectedStart || _anchor > SelectedStart + SelectedLength)
        {
            _anchor = SelectedStart;
        }

        _caret = Boundary(Math.Clamp(position, 0, TextLength), false);
        if (!extend)
        {
            _anchor = _caret;
        }

        // The moving end of a selection that grows forward faces back into it, and the other way round.
        _caretDirection = extend && _anchor != _caret ? MovingEndDirection() : direction;

        UpdateSelection();
        InvalidateContent();
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new Automation.Peers.RichTextBoxAutomationPeer(this);

    /// <summary>Invalidates inherited document layout when editor formatting changes.</summary>
    /// <param name="e">The changed editor property.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        InvalidateSourceLayout(e);
        base.OnPropertyChanged(e);
        NotifyContentView(e.Property);
        OnImePropertyChanged(e.Property);
        if (_document is not null && ReferenceEquals(e.Property, IsDocumentEnabledProperty))
        {
            _document.DocumentInteractionEnabled = IsDocumentEnabled;
            _document.RefreshInteractionEnabled();
            InvalidateRichLayout();
            InvalidateContent();
        }

        if (_document is null || !(Documents.TextElement.IsFormattingProperty(e.Property) || IsTextOptionProperty(e.Property)))
        {
            return;
        }

        InvalidateContentMeasure();
        InvalidateContent();
    }

    /// <inheritdoc/>
    /// <param name="args">The committed editor property change.</param>
    /// <param name="state">The state captured before publication.</param>
    protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
    {
        try
        {
            if (_document is not null && ReferenceEquals(args.Property, IsDocumentEnabledProperty))
            {
                _document.DocumentInteractionEnabled = IsDocumentEnabled;
                _document.RefreshDocumentPresentation();
            }
            else if (_document is not null && _document.Parent is null && ReferenceEquals(_document.GetContentContextParent(), this) &&
                CanPropagateCurrentInheritedValue(args.Property) &&
                args.Property.GetMetadata(typeof(Documents.FlowDocument)) is FrameworkPropertyMetadata { Inherits: true })
            {
                using var inheritedRefresh = BeginInheritedChildRefresh(_document, args.Property);
                _document.RefreshInheritedProperty(args.Property);
            }
        }
        finally
        {
            base.EndPropertyChange(args, state);
        }
    }

    /// <summary>Inserts accepted composed text.</summary>
    /// <param name="e">The composed text event.</param>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e.TextComposition is Documents.FrameworkTextComposition composition && ReferenceEquals(composition.Owner, this))
        {
            CompleteIme(composition);
            e.Handled = true;
            return;
        }

        if (IsReadOnly)
        {
            return;
        }

        var text = FilterInput(e.Text);
        if (text.Length == 0)
        {
            return;
        }

        ExtendSelectionForOvertype(text);
        ReplaceSelection(text);
        e.Handled = true;
    }

    /// <summary>Gets the position behind the object of a block container for the position in front of it.</summary>
    /// <param name="start">The position in front of the object.</param>
    /// <returns>The position inside the container behind its object, or null when the position is not in front of the object of a block container.</returns>
    private static Documents.TextPointer? AfterEmbeddedObject(Documents.TextPointer start) =>
        start.Parent is Documents.BlockUIContainer && start.GetPointerContext(Documents.LogicalDirection.Forward) == Documents.TextPointerContext.EmbeddedElement
            ? start.GetPositionAtOffset(1, start.LogicalDirection)
            : null;

    /// <summary>Validates custom split metadata before an append can modify any existing content.</summary>
    /// <param name="insertion">The insertion scope.</param>
    private static void VerifyAppendSplitTypes(Documents.TextPointer insertion)
    {
        for (var parent = insertion.Parent as Documents.TextElement; parent is Documents.Run or Documents.Span; parent = parent.Parent as Documents.TextElement)
        {
            RPF.TextElementSplitTypeRegistry.VerifyCanSplit(parent.GetType());
        }
    }

    /// <summary>Clones a document into an editor snapshot and records which content of the document the clone shows.</summary>
    /// <param name="source">The document to clone.</param>
    /// <param name="start">The selection start.</param>
    /// <param name="length">The selection length.</param>
    /// <param name="caret">The active endpoint.</param>
    /// <param name="typingFormatting">The future input formatting.</param>
    /// <param name="previous">The snapshot before the edit that is being captured, whose blocks a snapshot shares when the edit named the blocks it changed, or null.</param>
    /// <param name="selectionSymbols">The original anchor and moving symbols for a structural selection.</param>
    /// <returns>The snapshot.</returns>
    private static EditorState Snapshot(
        Documents.FlowDocument source,
        int start,
        int length,
        int caret,
        Dictionary<DependencyProperty, object?> typingFormatting,
        EditorState? previous = null,
        (int Anchor, int Moving)? selectionSymbols = null)
    {
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var generation = source.HasActiveMutation ? -1 : source.LayoutGeneration;
        var blocks = previous is { Source: { } earlier, Generation: >= 0 } && ReferenceEquals(earlier, source) ? source.TryCaptureBlocks(previous.Document, previous.Generation) : null;
        blocks ??= source.CaptureBlocks();
        Documents.FlowDocument.AddCapturedBytes(GC.GetAllocatedBytesForCurrentThread() - allocated);
        return new(blocks, start, length, caret, typingFormatting, null, source, generation == source.LayoutGeneration ? generation : -1, selectionSymbols);
    }

    /// <summary>Removes the paragraph break that ends the plain text of a document.</summary>
    /// <param name="text">The plain text of the document.</param>
    /// <returns>The text without its final paragraph break.</returns>
    private static string TrimFinalParagraphBreak(string text) => text.EndsWith("\r\n", StringComparison.Ordinal) ? text[..^"\r\n".Length] : text;

    /// <summary>Toggles underline while retaining other text decorations.</summary>
    private void ToggleUnderline()
    {
        var decorations = new TextDecorationCollection();
        var underline = false;
        if (Selection.GetPropertyValue(Documents.TextElement.TextDecorationsProperty) is TextDecorationCollection current)
        {
            foreach (var decoration in current)
            {
                if (decoration.Location == TextDecorationLocation.Underline)
                {
                    underline = true;
                }
                else
                {
                    decorations.Add(decoration.CloneCurrentValue());
                }
            }
        }

        if (!underline)
        {
            decorations.Add(new TextDecoration { Location = TextDecorationLocation.Underline });
        }

        Selection.ApplyPropertyValue(Documents.TextElement.TextDecorationsProperty, decorations);
    }

    /// <summary>Removes unsupported input characters.</summary>
    /// <param name="text">The incoming text.</param>
    /// <returns>The accepted text.</returns>
    private string FilterInput(string text)
    {
        if (!AcceptsReturn)
        {
            text = text.Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal);
        }

        return AcceptsTab ? text : text.Replace("\t", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Loads a formatted selection while preserving edit history and typing state.</summary>
    /// <param name="data">The clipboard representations.</param>
    private void PasteFormatted(IDataObject data) => _ = TryPasteFormatted(data, null, false);

    /// <summary>Loads a formatted selection while preserving edit history and typing state.</summary>
    /// <param name="data">The clipboard representations.</param>
    /// <param name="format">The first format to try, or null for the richest.</param>
    /// <param name="richOnly">Whether the plain text formats are left to the caller.</param>
    /// <returns>Whether a representation was inserted.</returns>
    private bool TryPasteFormatted(IDataObject data, string? format, bool richOnly)
    {
        VerifyAccess();
        _previous = Capture();
        _editingSelection = true;
        var pasted = false;
        try
        {
            pasted = Documents.RichDocumentFormats.TryLoadSelection(Selection, data, format, richOnly);
            if (pasted)
            {
                SelectOffsets(Selection.End.Utf16Offset, 0, true);
            }
        }
        finally
        {
            _editingSelection = false;
        }

        _previous = Capture();
        return pasted;
    }

    /// <summary>Creates the clipboard representations of the selection, asking the SettingData and Copying events.</summary>
    /// <param name="isDragDrop">Whether the data is created for a drag, which WPF also asks the SettingData and Copying events for.</param>
    /// <returns>The data object, or null when an event cancelled the command.</returns>
    private IDataObject? CreateCopyData(bool isDragDrop = false)
    {
        var data = Documents.RichDocumentFormats.CopySelection(Selection, ConfirmDataFormat);
        var copying = new DataObjectCopyingEventArgs(data, isDragDrop);
        RaiseEvent(copying);
        return copying.CommandCancelled ? null : data;
    }

    /// <summary>Raises the SettingData event for a format about to be added to the copied data.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format.</param>
    /// <returns>Whether no handler cancelled the format.</returns>
    private bool ConfirmDataFormat(IDataObject data, string format)
    {
        var setting = new DataObjectSettingDataEventArgs(data, format);
        RaiseEvent(setting);
        return !setting.CommandCancelled;
    }

    /// <summary>Inserts the plain text of a data object, filtered for the editor.</summary>
    /// <param name="data">The data to paste.</param>
    private void PasteText(IDataObject data)
    {
        var text = data.GetData(DataFormats.UnicodeText, true) as string ?? data.GetData(DataFormats.Text, true) as string;
        if (text is null)
        {
            return;
        }

        ReplaceSelection(FilterInput(text));
    }

    /// <summary>Gets the final insertion scope, leaving a final hyperlink before appended content.</summary>
    /// <returns>The insertion position.</returns>
    private Documents.TextPointer GetAppendInsertion()
    {
        var insertion = Documents.TextPointer.FromTextOffset(Document, TextLength, Documents.LogicalDirection.Backward).GetInsertionPosition(Documents.LogicalDirection.Backward);
        for (var parent = insertion.Parent as Documents.TextElement; parent is not null; parent = parent.Parent as Documents.TextElement)
        {
            if (parent is Documents.Hyperlink hyperlink)
            {
                insertion = hyperlink.ElementEnd;
            }
        }

        return insertion;
    }

    /// <summary>Appends in a retained text scope without rebuilding unrelated document content.</summary>
    /// <param name="text">The appended text.</param>
    /// <param name="insertion">The insertion scope.</param>
    private void InsertAppendedText(string text, Documents.TextPointer insertion)
    {
        if (insertion.Parent is Documents.BlockUIContainer)
        {
            // The end of a document that ends with a block container is behind its object: the text takes the paragraph after it.
            new Documents.TextRange(insertion, insertion).Text = text;
            return;
        }

        if (!text.Contains('\r') && !text.Contains('\n'))
        {
            insertion.InsertTextInRun(text);
            return;
        }

        var document = Document;
        document.BeginChange();
        try
        {
            insertion = insertion.EnsureEditorTextScope();
            new Documents.TextRange(insertion, insertion).InsertEditorText(text);
        }
        finally
        {
            document.EndChange();
        }
    }

    /// <summary>Replaces selected content and advances the insertion point.</summary>
    /// <param name="text">The replacement text.</param>
    private void ReplaceSelection(string text)
    {
        VerifyAccess();
        if (TryReplaceCellRange(text))
        {
            return;
        }

        _previous = Capture();
        _editingSelection = true;
        try
        {
            Selection.Text = text;
            SelectOffsets(Selection.End.Utf16Offset, 0, true);
        }
        finally
        {
            _editingSelection = false;
        }

        _previous = Capture();
    }

    /// <summary>Deletes selected content or an adjacent text element.</summary>
    /// <param name="backwards">Whether to delete before the caret.</param>
    private void Delete(bool backwards)
    {
        if (SelectedLength == 0 && TryCrossBlockContainer(backwards))
        {
            return;
        }

        if (SelectedLength == 0)
        {
            var caret = CaretOffset;
            var other = Boundary(Math.Clamp(caret + (backwards ? -1 : 1), 0, TextLength), !backwards);
            if (other != caret && TryCrossTableStructure(caret, other, backwards))
            {
                return;
            }

            SelectOffsets(Math.Min(caret, other), Math.Abs(caret - other));
        }

        if (SelectedLength == 0)
        {
            return;
        }

        ReplaceSelection(string.Empty);
    }

    /// <summary>Gets an adjacent text-element position or selected edge.</summary>
    /// <param name="extend">Whether selection is extended.</param>
    /// <param name="forward">Whether to move forward.</param>
    /// <returns>The target offset.</returns>
    private int HorizontalTarget(bool extend, bool forward)
    {
        if (!extend && SelectedLength > 0)
        {
            return forward ? SelectedStart + SelectedLength : SelectedStart;
        }

        return Boundary(Math.Clamp(CaretOffset + (forward ? 1 : -1), 0, TextLength), forward);
    }

    /// <summary>Finds a neighboring line at the current column.</summary>
    /// <param name="direction">The line direction.</param>
    /// <returns>The target offset.</returns>
    private int VerticalTarget(int direction)
    {
        var caret = CaretOffset;
        if (TryGetCellVerticalTarget(caret, direction, out var cellTarget))
        {
            return cellTarget;
        }

        var start = LineStart(caret);
        var end = LineEnd(caret);
        var delimiter = Text.AsSpan(end).StartsWith("\r\n", StringComparison.Ordinal) ? "\r\n".Length : 1;
        var previous = start == 0 ? 0 : LineStart(start - 1);
        var next = direction < 0 ? previous : Math.Min(TextLength, end + delimiter);
        return Boundary(Math.Min(LineEnd(next), next + caret - start), false);
    }

    /// <summary>Finds the beginning of the current line.</summary>
    /// <param name="position">The current offset.</param>
    /// <returns>The line start.</returns>
    private int LineStart(int position) => position == 0 ? 0 : Text.LastIndexOf('\n', position - 1) + 1;

    /// <summary>Finds the end of the current line before its delimiter.</summary>
    /// <param name="position">The current offset.</param>
    /// <returns>The line end.</returns>
    private int LineEnd(int position)
    {
        var end = Text.IndexOf('\n', position);
        if (end < 0)
        {
            return TextLength;
        }

        return end > 0 && Text[end - 1] == '\r' ? end - 1 : end;
    }

    /// <summary>Rounds a UTF-16 offset to a grapheme boundary.</summary>
    /// <param name="position">The UTF-16 offset.</param>
    /// <param name="forward">Whether to round forward.</param>
    /// <returns>The safe offset.</returns>
    private int Boundary(int position, bool forward) =>
        TextElementBoundary.TryFind(Document.GetSymbolSnapshot(), position, out var resolved) ? resolved : TextElementBoundary.Find(Text, position, forward);

    /// <summary>Creates a document pointer for an offset.</summary>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>The document pointer.</returns>
    private Documents.TextPointer Pointer(int offset) => Documents.TextPointer.FromCaretOffset(_document, offset);

    /// <summary>Creates a document pointer for an offset.</summary>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <param name="direction">The gravity of the pointer.</param>
    /// <returns>The document pointer.</returns>
    private Documents.TextPointer Pointer(int offset, Documents.LogicalDirection direction) => Documents.TextPointer.FromCaretOffset(_document, offset, direction);

    /// <summary>Gets the state that stands for the document of an editor that remembers no history, which holds no block and is never restored.</summary>
    /// <returns>The state, which is made once for the editor.</returns>
    private EditorState GetUnrecordedState() =>
        _unrecordedState ??= new(Documents.BlockSnapshot.Create(new(), []), 0, 0, 0, _noTypingFormatting);

    /// <summary>Captures the document and active selection.</summary>
    /// <param name="preserveSymbols">Whether to retain structural insertion positions across a paragraph split.</param>
    /// <returns>The formatted editor snapshot.</returns>
    private EditorState Capture(bool preserveSymbols = false)
    {
        if (!RecordsHistory)
        {
            return _previous;
        }

        var document = Document;
        var typing = CaptureTypingFormatting();
        var symbols = Selection.TableCorners;
        if (preserveSymbols)
        {
            symbols ??= (Selection.Start.SymbolOffset, Selection.End.SymbolOffset);
        }

        return _previous.Shows(document)
            ? _previous with { Start = SelectedStart, Length = SelectedLength, Caret = CaretOffset, TypingFormatting = typing, Changes = null, SelectionSymbols = symbols }
            : Snapshot(document, SelectedStart, SelectedLength, CaretOffset, typing, _previous, symbols);
    }

    /// <summary>Keeps the text of the document for the next read unless a mutation is active or the content changed while it was read.</summary>
    /// <param name="document">The document that was read.</param>
    /// <param name="generation">The generation of the content that was read.</param>
    /// <param name="text">The text of the content.</param>
    private void RememberText(Documents.FlowDocument document, long generation, string text)
    {
        if (document.HasActiveMutation || generation != document.LayoutGeneration)
        {
            return;
        }

        _textCache = text;
        _textCacheDocument = document;
        _textCacheGeneration = generation;
    }

    /// <summary>Copies pending character formatting without retaining mutable decoration collections.</summary>
    /// <returns>The pending character formatting snapshot, which is one shared empty snapshot while nothing is pending.</returns>
    private Dictionary<DependencyProperty, object?> CaptureTypingFormatting()
    {
        var typing = Selection.TypingFormatting;
        if (typing.Count == 0)
        {
            return _noTypingFormatting;
        }

        var formatting = new Dictionary<DependencyProperty, object?>(typing.Count);
        foreach (var property in typing)
        {
            formatting.Add(property.Key, Documents.TextElement.CloneFormattingValue(property.Value));
        }

        return formatting;
    }

    /// <summary>Updates the range without losing its active endpoint.</summary>
    private void UpdateSelection()
    {
        _movingSelection = true;
        try
        {
            var direction = _anchor == _caret ? _caretDirection : Documents.LogicalDirection.Forward;
            var anchor = Pointer(_anchor, direction);
            var caret = _anchor == _caret ? anchor : Pointer(_caret, direction);
            if (_caret - _anchor == 1)
            {
                caret = AfterEmbeddedObject(anchor) ?? caret;
            }
            else if (_anchor - _caret == 1)
            {
                anchor = AfterEmbeddedObject(caret) ?? anchor;
            }

            Selection.Select(anchor, caret);
        }
        finally
        {
            _movingSelection = false;
        }
    }

    /// <summary>Gets the gravity of the moving end of a selection that is not empty, which faces into the selection.</summary>
    /// <returns>Backward when the selection grows forward from its anchor, otherwise Forward.</returns>
    private Documents.LogicalDirection MovingEndDirection() => _anchor < _caret ? Documents.LogicalDirection.Backward : Documents.LogicalDirection.Forward;

    /// <summary>Tracks externally changed selection boundaries and typing formatting.</summary>
    /// <param name="sender">The selected range.</param>
    /// <param name="args">The event arguments.</param>
    private void HandleSelectionChanged(object? sender, EventArgs args)
    {
        if (!_movingSelection)
        {
            if (!_editingSelection && (SelectedStart != Math.Min(_anchor, _caret) || Selection.End.Utf16Offset != Math.Max(_anchor, _caret)))
            {
                Selection.TypingFormatting.Clear();
            }

            TrackSelectionEndpoints();
        }

        // The inserted paragraph break belongs to the new document, not the undo snapshot.
        if (!_editingSelection || !Document.HasPendingChange)
        {
            _previous = _previous with { Start = SelectedStart, Length = SelectedLength, Caret = CaretOffset, TypingFormatting = CaptureTypingFormatting(), SelectionSymbols = Selection.TableCorners };
        }

        EnsureCaretVisible();
        if (!Selection.IsFormattingChange && !_restoringAppendSelection)
        {
            OnSelectionChanged(new());
        }

        InvalidateContent();
    }

    /// <summary>Projects the ordered range onto editor offsets while preserving the moving table edge.</summary>
    private void TrackSelectionEndpoints()
    {
        var start = Boundary(SelectedStart, false);
        var end = SelectedLength == 0 ? start : Boundary(Selection.End.Utf16Offset, true);
        (_anchor, _caret) = Selection.IsBackwardTableSelection ? (end, start) : (start, end);
        _caretDirection = start == end ? Selection.End.LogicalDirection : MovingEndDirection();
        if (start != SelectedStart || end != Selection.End.Utf16Offset)
        {
            UpdateSelection();
        }
    }

    /// <summary>Records document mutations and publishes the change event.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="attachmentVersion">The subscription identity.</param>
    /// <param name="args">The mutation spans for this notification.</param>
    private void DocumentChanged(object? sender, long attachmentVersion, EventArgs args)
    {
        if (_applyingPagePadding)
        {
            return;
        }

        if (sender is Documents.FlowDocument stranded &&
            _strandedDocumentHandlers?.TryGetValue(stranded, out var subscription) == true && subscription.Version == attachmentVersion)
        {
            PublishChange(UndoAction.Clear);
            return;
        }

        if (_documentAttachmentVersion != attachmentVersion || !ReferenceEquals(sender, _document))
        {
            return;
        }

        if (!_imeEditing)
        {
            AbandonImeComposition();
        }

        var previous = Capture();
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return;
        }

        CompleteDocumentChange(previous, args);
    }

    /// <summary>Records a completed document mutation and publishes its immutable event spans.</summary>
    /// <param name="previous">The new document snapshot.</param>
    /// <param name="args">The event's mutation spans.</param>
    private void CompleteDocumentChange(EditorState previous, EventArgs args)
    {
        var changes = (args as Documents.DocumentTextChangeEventArgs)?.Changes ?? [];
        RecordDocumentUndo(changes);
        _redo.Clear();
        _previous = previous;
        PublishChange(IsUndoEnabled && UndoLimit != 0 ? UndoAction.Create : UndoAction.Clear, changes);
    }

    /// <summary>Records the first document snapshot of a change transaction.</summary>
    /// <param name="changes">The current content spans.</param>
    private void RecordDocumentUndo(TextChange[] changes)
    {
        if (!RecordsHistory || !IsUndoEnabled || UndoLimit == 0)
        {
            return;
        }

        if (!IsInChangeBlock || !ChangeBlockRecordedUndo)
        {
            _undo.Push(_previous);
        }

        var state = _undo.Peek();
        var accumulated = new TextChangeAccumulator(state.Changes);
        foreach (var change in changes)
        {
            accumulated.Add(change.Offset, change.RemovedLength, change.AddedLength);
        }

        _undo.ReplaceTop(state with { Changes = accumulated.Snapshot() });
        TrimDocumentUndoHistory();
        ChangeBlockRecordedUndo = IsInChangeBlock;
    }

    /// <summary>Keeps only the configured number of newest document history units.</summary>
    private void TrimDocumentUndoHistory()
    {
        var limit = UndoLimit;
        if (limit <= 0 || _undo.Count <= limit)
        {
            return;
        }

        _undo.TrimTo(limit);
    }

    /// <summary>Restores one document history entry.</summary>
    /// <param name="source">The source history stack.</param>
    /// <param name="destination">The reverse history stack.</param>
    /// <returns>Whether a document was restored.</returns>
    private bool RestoreHistory(StateStack source, StateStack destination)
    {
        VerifyAccess();
        if (IsReadOnly || !source.TryPop(out var state))
        {
            return false;
        }

        AbandonImeComposition();
        var document = _document;
        var attachmentVersion = _documentAttachmentVersion;
        var reverse = Capture();
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return true;
        }

        var changes = TextChangeAccumulator.Invert(state.Changes);
        destination.Push(reverse with { Changes = changes });
        document.Changed -= _documentChangedHandler;
        try
        {
            document.RestoreFrom(state.Document);
        }
        finally
        {
            if (_documentAttachmentVersion == attachmentVersion)
            {
                document.Changed += _documentChangedHandler;
            }
        }

        if (_documentAttachmentVersion != attachmentVersion)
        {
            return true;
        }

        RestoreSelection(state);
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return true;
        }

        _caret = state.Caret;
        _anchor = state.Caret == state.Start ? state.Start + state.Length : state.Start;
        foreach (var formatting in state.TypingFormatting)
        {
            Selection.TypingFormatting[formatting.Key] = formatting.Value;
        }

        var previous = Capture();
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return true;
        }

        _previous = previous;
        PublishHistoryChange(source, changes);
        return true;
    }

    /// <summary>Restores original table corners so an expanded row end cannot enter the next row.</summary>
    /// <param name="state">The restored editor state.</param>
    private void RestoreSelection(EditorState state)
    {
        if (state.SelectionSymbols is not { } corners)
        {
            SelectOffsets(state.Start, state.Length);
            return;
        }

        Selection.TypingFormatting.Clear();
        Selection.Select(
            Documents.TextPointer.CreateSymbol(Document, corners.Anchor),
            Documents.TextPointer.CreateSymbol(Document, corners.Moving));
    }

    /// <summary>Publishes the direction and spans of a restored history unit.</summary>
    /// <param name="source">The source history stack.</param>
    /// <param name="changes">The restored spans.</param>
    private void PublishHistoryChange(StateStack source, TextChange[] changes) =>
        PublishChange(ReferenceEquals(source, _undo) ? UndoAction.Undo : UndoAction.Redo, changes);

    /// <summary>Reserves a document before any callback-capable editor preparation.</summary>
    /// <param name="document">The document to reserve.</param>
    private void ReserveDocument(Documents.FlowDocument document)
    {
        document.VerifyAccess();
        if (document.EditorOwner is not null)
        {
            throw new ArgumentException("Document already belongs to another RichTextBox.");
        }

        document.EditorOwner = this;
    }

    /// <summary>Commits document ownership and selection before publishing inherited changes.</summary>
    /// <param name="document">The replacement document.</param>
    private void AttachDocument(Documents.FlowDocument document)
    {
        ReserveDocument(document);
        AbandonImeComposition();
        Documents.TextSelection selection;
        EditorState previous;
        try
        {
            var start = Documents.TextPointer.FromTextOffset(document, 0).GetInsertionPosition(Documents.LogicalDirection.Forward);
            selection = new(start, start);
            previous = RecordsHistory ? Snapshot(document, 0, 0, 0, []) : GetUnrecordedState();
        }
        catch
        {
            document.EditorOwner = null;
            throw;
        }

        _documentAttachmentVersion = unchecked(_documentAttachmentVersion + 1);
        var attachmentVersion = _documentAttachmentVersion;
        var detached = _document;
        InvalidateRichLayout();
        DetachDocumentForReplacement(detached, document, attachmentVersion);
        ReleaseDocumentSubscription(detached);
        _documentAttachmentVersion = unchecked(_documentAttachmentVersion + 1);
        attachmentVersion = _documentAttachmentVersion;
        _selection.Changed -= HandleSelectionChanged;
        _document.EditorOwner = null;
        _document.SetFormattingOwnerWithoutNotification(null);
        _document.DocumentInteractionEnabled = null;
        _document = document;
        if (RecordsHistory)
        {
            document.TrackTextChanges();
        }

        _selection = selection;
        _caret = 0;
        _anchor = 0;
        _implicitDocument = false;
        _undo.Clear();
        _redo.Clear();
        _previous = previous;
        document.SetFormattingOwnerWithoutNotification(this);
        document.DocumentInteractionEnabled = IsDocumentEnabled;
        RemoveStrandedDocumentSubscription(document);
        _documentChangedHandler = (sender, args) => DocumentChanged(sender, attachmentVersion, args);
        document.Changed += _documentChangedHandler;
        selection.Changed += HandleSelectionChanged;
        try
        {
            PublishDocumentAttachment(document, attachmentVersion);
        }
        finally
        {
            detached.RefreshInteractionEnabled();
            document.RefreshInteractionEnabled();
        }
    }

    /// <summary>Detaches logical ancestry before changing the editor's visible document.</summary>
    /// <param name="detached">The document currently selected by the editor.</param>
    /// <param name="document">The reserved replacement document.</param>
    /// <param name="attachmentVersion">The replacement operation's identity.</param>
    private void DetachDocumentForReplacement(Documents.FlowDocument detached, Documents.FlowDocument document, long attachmentVersion)
    {
        detached.SetFormattingOwnerWithoutNotification(null);
        detached.DocumentInteractionEnabled = null;
        try
        {
            RemoveLogicalChild(detached);
        }
        catch
        {
            if (_documentAttachmentVersion == attachmentVersion && ReferenceEquals(_document, detached))
            {
                detached.Changed -= _documentChangedHandler;
                _documentChangedHandler = (sender, args) => DocumentChanged(sender, attachmentVersion, args);
                detached.Changed += _documentChangedHandler;
            }

            if (ReferenceEquals(document.EditorOwner, this) && !ReferenceEquals(_document, document))
            {
                document.EditorOwner = null;
            }

            throw;
        }
    }

    /// <summary>Retains the native notification route when detachment callbacks installed another document.</summary>
    /// <param name="detached">The document whose logical detachment was requested.</param>
    private void ReleaseDocumentSubscription(Documents.FlowDocument detached)
    {
        if (ReferenceEquals(_document, detached))
        {
            detached.Changed -= _documentChangedHandler;
            return;
        }

        RemoveStrandedDocumentSubscription(_document);
        (_strandedDocumentHandlers ??= [])[_document] = (_documentAttachmentVersion, _documentChangedHandler);
    }

    /// <summary>Removes a retained subscription before the same document acquires a fresh attachment.</summary>
    /// <param name="document">The document being attached or recorded.</param>
    private void RemoveStrandedDocumentSubscription(Documents.FlowDocument document)
    {
        if (_strandedDocumentHandlers?.Remove(document, out var subscription) != true)
        {
            return;
        }

        document.Changed -= subscription.Handler;
    }

    /// <summary>Publishes only the still-current attachment after inherited callbacks.</summary>
    /// <param name="document">The replacement document.</param>
    /// <param name="attachmentVersion">The committed attachment identity.</param>
    private void PublishDocumentAttachment(Documents.FlowDocument document, long attachmentVersion)
    {
        if (_documentAttachmentVersion == attachmentVersion && ReferenceEquals(_document, document))
        {
            AddLogicalChildIfCurrent(document, () => _documentAttachmentVersion == attachmentVersion && ReferenceEquals(_document, document));
        }

        if (_documentAttachmentVersion != attachmentVersion || !ReferenceEquals(_document, document))
        {
            return;
        }

        var previous = Capture();
        if (_documentAttachmentVersion != attachmentVersion)
        {
            return;
        }

        _previous = previous;
        PublishChange();
    }

    /// <summary>Invalidates content layout and raises the routed text change.</summary>
    /// <param name="undoAction">The native history action associated with the notification.</param>
    /// <param name="changes">The public content spans.</param>
    private void PublishChange(UndoAction undoAction = UndoAction.None, TextChange[]? changes = null)
    {
        InvalidateRichLayoutKeepingEditBase();
        InvalidateContentMeasure();
        InvalidateContent();
        OnTextChanged(new(TextChangedEvent, undoAction, changes ?? []));
    }

    /// <summary>Stores a formatted document and its selection.</summary>
    /// <param name="Document">The detached copies of the blocks of the document, and the formatting of the document.</param>
    /// <param name="Start">The selection start.</param>
    /// <param name="Length">The selection length.</param>
    /// <param name="Caret">The active endpoint.</param>
    /// <param name="TypingFormatting">The future input formatting.</param>
    /// <param name="Changes">The edits recorded since this snapshot.</param>
    /// <param name="Source">The document that was cloned, or null when the snapshot was not made from a document of this editor.</param>
    /// <param name="Generation">The generation of the content of the source when it was cloned, or a negative number when the clone cannot stand in for later captures.</param>
    /// <param name="SelectionSymbols">The original selection in document symbols for structural edits.</param>
    private sealed record EditorState(
        Documents.BlockSnapshot Document,
        int Start,
        int Length,
        int Caret,
        Dictionary<DependencyProperty, object?> TypingFormatting,
        TextChange[]? Changes = null,
        Documents.FlowDocument? Source = null,
        long Generation = -1,
        (int Anchor, int Moving)? SelectionSymbols = null)
    {
        /// <summary>Checks whether the clone of the snapshot still shows the content of a document, so that capturing the document again needs no new clone.</summary>
        /// <param name="document">The document that is captured.</param>
        /// <returns>Whether the document is the source, has not changed since the clone was made, and holds no embedded visuals, whose snapshots are bound to one clone.</returns>
        internal bool Shows(Documents.FlowDocument document) =>
            Generation >= 0 && ReferenceEquals(Source, document) && !document.HasActiveMutation && Generation == document.LayoutGeneration && !Document.Shell.HasEmbeddedSnapshots;
    }
}

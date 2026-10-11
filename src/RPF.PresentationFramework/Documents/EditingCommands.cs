// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides the standard editing commands, such as bold, alignment and caret movement in a document.</summary>
public static class EditingCommands
{
    /// <summary>Gets the command named AlignCenter.</summary>
    public static RoutedUICommand AlignCenter { get; } = new(
        "Align Center",
        nameof(AlignCenter),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.E, ModifierKeys.Control) });

    /// <summary>Gets the command named AlignJustify.</summary>
    public static RoutedUICommand AlignJustify { get; } = new(
        "Align Justify",
        nameof(AlignJustify),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.J, ModifierKeys.Control) });

    /// <summary>Gets the command named AlignLeft.</summary>
    public static RoutedUICommand AlignLeft { get; } = new(
        "Align Left",
        nameof(AlignLeft),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.L, ModifierKeys.Control) });

    /// <summary>Gets the command named AlignRight.</summary>
    public static RoutedUICommand AlignRight { get; } = new(
        "Align Right",
        nameof(AlignRight),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.R, ModifierKeys.Control) });

    /// <summary>Gets the command named Backspace.</summary>
    public static RoutedUICommand Backspace { get; } = new(
        "Backspace",
        nameof(Backspace),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Back) });

    /// <summary>Gets the command named CorrectSpellingError.</summary>
    public static RoutedUICommand CorrectSpellingError { get; } = new(
        "Correct Spelling Error",
        nameof(CorrectSpellingError),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named DecreaseFontSize.</summary>
    public static RoutedUICommand DecreaseFontSize { get; } = new(
        "Decrease Font Size",
        nameof(DecreaseFontSize),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named DecreaseIndentation.</summary>
    public static RoutedUICommand DecreaseIndentation { get; } = new(
        "Decrease Indentation",
        nameof(DecreaseIndentation),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named Delete.</summary>
    public static RoutedUICommand Delete { get; } = new(
        "Delete",
        nameof(Delete),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Delete) });

    /// <summary>Gets the command named DeleteNextWord.</summary>
    public static RoutedUICommand DeleteNextWord { get; } = new(
        "Delete Next Word",
        nameof(DeleteNextWord),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Delete, ModifierKeys.Control) });

    /// <summary>Gets the command named DeletePreviousWord.</summary>
    public static RoutedUICommand DeletePreviousWord { get; } = new(
        "Delete Previous Word",
        nameof(DeletePreviousWord),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Back, ModifierKeys.Control) });

    /// <summary>Gets the command named EnterLineBreak.</summary>
    public static RoutedUICommand EnterLineBreak { get; } = new(
        "Enter Line Break",
        nameof(EnterLineBreak),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Enter, ModifierKeys.Shift) });

    /// <summary>Gets the command named EnterParagraphBreak.</summary>
    public static RoutedUICommand EnterParagraphBreak { get; } = new(
        "Enter Paragraph Break",
        nameof(EnterParagraphBreak),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Enter) });

    /// <summary>Gets the command named IgnoreSpellingError.</summary>
    public static RoutedUICommand IgnoreSpellingError { get; } = new(
        "Ignore Spelling Error",
        nameof(IgnoreSpellingError),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named IncreaseFontSize.</summary>
    public static RoutedUICommand IncreaseFontSize { get; } = new(
        "Increase Font Size",
        nameof(IncreaseFontSize),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named IncreaseIndentation.</summary>
    public static RoutedUICommand IncreaseIndentation { get; } = new(
        "Increase Indentation",
        nameof(IncreaseIndentation),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named MoveDownByLine.</summary>
    public static RoutedUICommand MoveDownByLine { get; } = new(
        "Move Down By Line",
        nameof(MoveDownByLine),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Down) });

    /// <summary>Gets the command named MoveDownByPage.</summary>
    public static RoutedUICommand MoveDownByPage { get; } = new(
        "Move Down By Page",
        nameof(MoveDownByPage),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.PageDown) });

    /// <summary>Gets the command named MoveDownByParagraph.</summary>
    public static RoutedUICommand MoveDownByParagraph { get; } = new(
        "Move Down By Paragraph",
        nameof(MoveDownByParagraph),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Down, ModifierKeys.Control) });

    /// <summary>Gets the command named MoveLeftByCharacter.</summary>
    public static RoutedUICommand MoveLeftByCharacter { get; } = new(
        "Move Left By Character",
        nameof(MoveLeftByCharacter),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Left) });

    /// <summary>Gets the command named MoveLeftByWord.</summary>
    public static RoutedUICommand MoveLeftByWord { get; } = new(
        "Move Left By Word",
        nameof(MoveLeftByWord),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Left, ModifierKeys.Control) });

    /// <summary>Gets the command named MoveRightByCharacter.</summary>
    public static RoutedUICommand MoveRightByCharacter { get; } = new(
        "Move Right By Character",
        nameof(MoveRightByCharacter),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Right) });

    /// <summary>Gets the command named MoveRightByWord.</summary>
    public static RoutedUICommand MoveRightByWord { get; } = new(
        "Move Right By Word",
        nameof(MoveRightByWord),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Right, ModifierKeys.Control) });

    /// <summary>Gets the command named MoveToDocumentEnd.</summary>
    public static RoutedUICommand MoveToDocumentEnd { get; } = new(
        "Move To Document End",
        nameof(MoveToDocumentEnd),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.End, ModifierKeys.Control) });

    /// <summary>Gets the command named MoveToDocumentStart.</summary>
    public static RoutedUICommand MoveToDocumentStart { get; } = new(
        "Move To Document Start",
        nameof(MoveToDocumentStart),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Home, ModifierKeys.Control) });

    /// <summary>Gets the command named MoveToLineEnd.</summary>
    public static RoutedUICommand MoveToLineEnd { get; } = new(
        "Move To Line End",
        nameof(MoveToLineEnd),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.End) });

    /// <summary>Gets the command named MoveToLineStart.</summary>
    public static RoutedUICommand MoveToLineStart { get; } = new(
        "Move To Line Start",
        nameof(MoveToLineStart),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Home) });

    /// <summary>Gets the command named MoveUpByLine.</summary>
    public static RoutedUICommand MoveUpByLine { get; } = new(
        "Move Up By Line",
        nameof(MoveUpByLine),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Up) });

    /// <summary>Gets the command named MoveUpByPage.</summary>
    public static RoutedUICommand MoveUpByPage { get; } = new(
        "Move Up By Page",
        nameof(MoveUpByPage),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.PageUp) });

    /// <summary>Gets the command named MoveUpByParagraph.</summary>
    public static RoutedUICommand MoveUpByParagraph { get; } = new(
        "Move Up By Paragraph",
        nameof(MoveUpByParagraph),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Up, ModifierKeys.Control) });

    /// <summary>Gets the command named SelectDownByLine.</summary>
    public static RoutedUICommand SelectDownByLine { get; } = new(
        "Select Down By Line",
        nameof(SelectDownByLine),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Down, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectDownByPage.</summary>
    public static RoutedUICommand SelectDownByPage { get; } = new(
        "Select Down By Page",
        nameof(SelectDownByPage),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.PageDown, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectDownByParagraph.</summary>
    public static RoutedUICommand SelectDownByParagraph { get; } = new(
        "Select Down By Paragraph",
        nameof(SelectDownByParagraph),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Down, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectLeftByCharacter.</summary>
    public static RoutedUICommand SelectLeftByCharacter { get; } = new(
        "Select Left By Character",
        nameof(SelectLeftByCharacter),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Left, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectLeftByWord.</summary>
    public static RoutedUICommand SelectLeftByWord { get; } = new(
        "Select Left By Word",
        nameof(SelectLeftByWord),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Left, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectRightByCharacter.</summary>
    public static RoutedUICommand SelectRightByCharacter { get; } = new(
        "Select Right By Character",
        nameof(SelectRightByCharacter),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Right, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectRightByWord.</summary>
    public static RoutedUICommand SelectRightByWord { get; } = new(
        "Select Right By Word",
        nameof(SelectRightByWord),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Right, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectToDocumentEnd.</summary>
    public static RoutedUICommand SelectToDocumentEnd { get; } = new(
        "Select To Document End",
        nameof(SelectToDocumentEnd),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.End, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectToDocumentStart.</summary>
    public static RoutedUICommand SelectToDocumentStart { get; } = new(
        "Select To Document Start",
        nameof(SelectToDocumentStart),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Home, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectToLineEnd.</summary>
    public static RoutedUICommand SelectToLineEnd { get; } = new(
        "Select To Line End",
        nameof(SelectToLineEnd),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.End, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectToLineStart.</summary>
    public static RoutedUICommand SelectToLineStart { get; } = new(
        "Select To Line Start",
        nameof(SelectToLineStart),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Home, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectUpByLine.</summary>
    public static RoutedUICommand SelectUpByLine { get; } = new(
        "Select Up By Line",
        nameof(SelectUpByLine),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Up, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectUpByPage.</summary>
    public static RoutedUICommand SelectUpByPage { get; } = new(
        "Select Up By Page",
        nameof(SelectUpByPage),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.PageUp, ModifierKeys.Shift) });

    /// <summary>Gets the command named SelectUpByParagraph.</summary>
    public static RoutedUICommand SelectUpByParagraph { get; } = new(
        "Select Up By Paragraph",
        nameof(SelectUpByParagraph),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Up, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named TabBackward.</summary>
    public static RoutedUICommand TabBackward { get; } = new(
        "Tab Backward",
        nameof(TabBackward),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Tab, ModifierKeys.Shift) });

    /// <summary>Gets the command named TabForward.</summary>
    public static RoutedUICommand TabForward { get; } = new(
        "Tab Forward",
        nameof(TabForward),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Tab) });

    /// <summary>Gets the command named ToggleBold.</summary>
    public static RoutedUICommand ToggleBold { get; } = new(
        "Toggle Bold",
        nameof(ToggleBold),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.B, ModifierKeys.Control) });

    /// <summary>Gets the command named ToggleBullets.</summary>
    public static RoutedUICommand ToggleBullets { get; } = new(
        "Toggle Bullets",
        nameof(ToggleBullets),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named ToggleInsert.</summary>
    public static RoutedUICommand ToggleInsert { get; } = new(
        "Toggle Insert",
        nameof(ToggleInsert),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.Insert) });

    /// <summary>Gets the command named ToggleItalic.</summary>
    public static RoutedUICommand ToggleItalic { get; } = new(
        "Toggle Italic",
        nameof(ToggleItalic),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.I, ModifierKeys.Control) });

    /// <summary>Gets the command named ToggleNumbering.</summary>
    public static RoutedUICommand ToggleNumbering { get; } = new(
        "Toggle Numbering",
        nameof(ToggleNumbering),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named ToggleSubscript.</summary>
    public static RoutedUICommand ToggleSubscript { get; } = new(
        "Toggle Subscript",
        nameof(ToggleSubscript),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.OemPlus, ModifierKeys.Control) });

    /// <summary>Gets the command named ToggleSuperscript.</summary>
    public static RoutedUICommand ToggleSuperscript { get; } = new(
        "Toggle Superscript",
        nameof(ToggleSuperscript),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.OemPlus, ModifierKeys.Control | ModifierKeys.Shift) });

    /// <summary>Gets the command named ToggleUnderline.</summary>
    public static RoutedUICommand ToggleUnderline { get; } = new(
        "Toggle Underline",
        nameof(ToggleUnderline),
        typeof(EditingCommands),
        new() { new KeyGesture(Key.U, ModifierKeys.Control) });

    /// <summary>Gets the command named CopyFormat, which is internal as in WPF.</summary>
    internal static RoutedUICommand CopyFormat { get; } = new(
        "Copy Format",
        nameof(CopyFormat),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named PasteFormat, which is internal as in WPF.</summary>
    internal static RoutedUICommand PasteFormat { get; } = new(
        "Paste Format",
        nameof(PasteFormat),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named RemoveListMarkers, which is internal as in WPF.</summary>
    internal static RoutedUICommand RemoveListMarkers { get; } = new(
        "Remove List Markers",
        nameof(RemoveListMarkers),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named InsertTable, which is internal as in WPF.</summary>
    internal static RoutedUICommand InsertTable { get; } = new(
        "Insert Table",
        nameof(InsertTable),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named InsertRows, which is internal as in WPF.</summary>
    internal static RoutedUICommand InsertRows { get; } = new(
        "Insert Rows",
        nameof(InsertRows),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named InsertColumns, which is internal as in WPF.</summary>
    internal static RoutedUICommand InsertColumns { get; } = new(
        "Insert Columns",
        nameof(InsertColumns),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named DeleteRows, which is internal as in WPF.</summary>
    internal static RoutedUICommand DeleteRows { get; } = new(
        "Delete Rows",
        nameof(DeleteRows),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named DeleteColumns, which is internal as in WPF.</summary>
    internal static RoutedUICommand DeleteColumns { get; } = new(
        "Delete Columns",
        nameof(DeleteColumns),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named MergeCells, which is internal as in WPF.</summary>
    internal static RoutedUICommand MergeCells { get; } = new(
        "Merge Cells",
        nameof(MergeCells),
        typeof(EditingCommands),
        new());

    /// <summary>Gets the command named SplitCell, which is internal as in WPF.</summary>
    internal static RoutedUICommand SplitCell { get; } = new(
        "Split Cell",
        nameof(SplitCell),
        typeof(EditingCommands),
        new());
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf CommandConverter.cs, licensed under the MIT license.
using System.Windows.Documents;

namespace System.Windows.Input;

/// <summary>Converts command names using standard command lookup.</summary>
public sealed partial class CommandConverter
{
    /// <summary>Preserves the legacy converter-only font size command.</summary>
    private static readonly RoutedUICommand ApplyFontSize = new(nameof(ApplyFontSize), nameof(ApplyFontSize), typeof(EditingCommands));

    /// <summary>Preserves the legacy converter-only font family command.</summary>
    private static readonly RoutedUICommand ApplyFontFamily = new(nameof(ApplyFontFamily), nameof(ApplyFontFamily), typeof(EditingCommands));

    /// <summary>Preserves the legacy converter-only foreground command.</summary>
    private static readonly RoutedUICommand ApplyForeground = new(nameof(ApplyForeground), nameof(ApplyForeground), typeof(EditingCommands));

    /// <summary>Preserves the legacy converter-only background command.</summary>
    private static readonly RoutedUICommand ApplyBackground = new(nameof(ApplyBackground), nameof(ApplyBackground), typeof(EditingCommands));

    /// <summary>Looks up a standard Editing command.</summary>
    /// <param name="name">The command name.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand? GetEditingCommand(string name) => name switch
    {
        "ToggleInsert" => EditingCommands.ToggleInsert,
        "Delete" => EditingCommands.Delete,
        "Backspace" => EditingCommands.Backspace,
        "DeleteNextWord" => EditingCommands.DeleteNextWord,
        "DeletePreviousWord" => EditingCommands.DeletePreviousWord,
        "EnterParagraphBreak" => EditingCommands.EnterParagraphBreak,
        "EnterLineBreak" => EditingCommands.EnterLineBreak,
        "TabForward" => EditingCommands.TabForward,
        "TabBackward" => EditingCommands.TabBackward,
        "MoveRightByCharacter" => EditingCommands.MoveRightByCharacter,
        "MoveLeftByCharacter" => EditingCommands.MoveLeftByCharacter,
        "MoveRightByWord" => EditingCommands.MoveRightByWord,
        "MoveLeftByWord" => EditingCommands.MoveLeftByWord,
        "MoveDownByLine" => EditingCommands.MoveDownByLine,
        "MoveUpByLine" => EditingCommands.MoveUpByLine,
        "MoveDownByParagraph" => EditingCommands.MoveDownByParagraph,
        "MoveUpByParagraph" => EditingCommands.MoveUpByParagraph,
        "MoveDownByPage" => EditingCommands.MoveDownByPage,
        "MoveUpByPage" => EditingCommands.MoveUpByPage,
        "MoveToLineStart" => EditingCommands.MoveToLineStart,
        "MoveToLineEnd" => EditingCommands.MoveToLineEnd,
        "MoveToDocumentStart" => EditingCommands.MoveToDocumentStart,
        "MoveToDocumentEnd" => EditingCommands.MoveToDocumentEnd,
        "SelectRightByCharacter" => EditingCommands.SelectRightByCharacter,
        "SelectLeftByCharacter" => EditingCommands.SelectLeftByCharacter,
        "SelectRightByWord" => EditingCommands.SelectRightByWord,
        "SelectLeftByWord" => EditingCommands.SelectLeftByWord,
        "SelectDownByLine" => EditingCommands.SelectDownByLine,
        "SelectUpByLine" => EditingCommands.SelectUpByLine,
        "SelectDownByParagraph" => EditingCommands.SelectDownByParagraph,
        "SelectUpByParagraph" => EditingCommands.SelectUpByParagraph,
        "SelectDownByPage" => EditingCommands.SelectDownByPage,
        "SelectUpByPage" => EditingCommands.SelectUpByPage,
        "SelectToLineStart" => EditingCommands.SelectToLineStart,
        "SelectToLineEnd" => EditingCommands.SelectToLineEnd,
        "SelectToDocumentStart" => EditingCommands.SelectToDocumentStart,
        "SelectToDocumentEnd" => EditingCommands.SelectToDocumentEnd,
        "ToggleBold" => EditingCommands.ToggleBold,
        "ToggleItalic" => EditingCommands.ToggleItalic,
        "ToggleUnderline" => EditingCommands.ToggleUnderline,
        "ToggleSubscript" => EditingCommands.ToggleSubscript,
        "ToggleSuperscript" => EditingCommands.ToggleSuperscript,
        "IncreaseFontSize" => EditingCommands.IncreaseFontSize,
        "DecreaseFontSize" => EditingCommands.DecreaseFontSize,
        "AlignLeft" => EditingCommands.AlignLeft,
        "AlignCenter" => EditingCommands.AlignCenter,
        "AlignRight" => EditingCommands.AlignRight,
        "AlignJustify" => EditingCommands.AlignJustify,
        "ToggleBullets" => EditingCommands.ToggleBullets,
        "ToggleNumbering" => EditingCommands.ToggleNumbering,
        "IncreaseIndentation" => EditingCommands.IncreaseIndentation,
        "DecreaseIndentation" => EditingCommands.DecreaseIndentation,
        "CorrectSpellingError" => EditingCommands.CorrectSpellingError,
        "IgnoreSpellingError" => EditingCommands.IgnoreSpellingError,
        _ => GetLegacyEditingCommand(name)
    };

    /// <summary>Finds the converter-only legacy editing commands.</summary>
    /// <param name="name">The command name.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand? GetLegacyEditingCommand(string name) => name switch
    {
        nameof(ApplyFontSize) => ApplyFontSize,
        nameof(ApplyFontFamily) => ApplyFontFamily,
        nameof(ApplyForeground) => ApplyForeground,
        nameof(ApplyBackground) => ApplyBackground,
        _ => null
    };
}

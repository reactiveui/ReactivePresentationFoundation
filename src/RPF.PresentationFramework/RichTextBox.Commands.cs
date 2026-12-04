// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorCharacters.cs.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Registers and runs the character and paragraph formatting commands of the rich text box.</summary>
public partial class RichTextBox
{
    /// <summary>Defines the number of points in an inch.</summary>
    private const double PointsPerInch = 72;

    /// <summary>Defines the number of device independent pixels in an inch.</summary>
    private const double PixelsPerInch = 96;

    /// <summary>Defines the change of the font size of one step in device independent pixels, which is one point.</summary>
    private const double OneFontPoint = PointsPerInch / PixelsPerInch;

    /// <summary>Defines the largest font size that the formatting commands set, as the commands of Word do.</summary>
    private const double MaxFontPoint = 1638;

    /// <summary>Registers the formatting commands that only a rich text box handles.</summary>
    internal static void RegisterFormattingCommands()
    {
        var type = typeof(RichTextBox);
        RegisterFormatting(type, EditingCommands.ToggleBold, static box => box.ToggleCharacterFormat(Documents.TextElement.FontWeightProperty, FontWeights.Bold, FontWeights.Normal));
        RegisterFormatting(type, EditingCommands.ToggleItalic, static box => box.ToggleCharacterFormat(Documents.TextElement.FontStyleProperty, FontStyles.Italic, FontStyles.Normal));
        RegisterFormatting(type, EditingCommands.ToggleUnderline, static box => box.ToggleUnderline());
        RegisterFormatting(type, EditingCommands.IncreaseFontSize, static box => box.ChangeFontSize(OneFontPoint));
        RegisterFormatting(type, EditingCommands.DecreaseFontSize, static box => box.ChangeFontSize(-OneFontPoint));
        RegisterFormatting(type, EditingCommands.AlignLeft, static box => box.Selection.ApplyPropertyValue(Documents.Block.TextAlignmentProperty, TextAlignment.Left));
        RegisterFormatting(type, EditingCommands.AlignCenter, static box => box.Selection.ApplyPropertyValue(Documents.Block.TextAlignmentProperty, TextAlignment.Center));
        RegisterFormatting(type, EditingCommands.AlignRight, static box => box.Selection.ApplyPropertyValue(Documents.Block.TextAlignmentProperty, TextAlignment.Right));
        RegisterFormatting(type, EditingCommands.AlignJustify, static box => box.Selection.ApplyPropertyValue(Documents.Block.TextAlignmentProperty, TextAlignment.Justify));
        RegisterFormatting(type, EditingCommands.ToggleSubscript, static box => box.ToggleScript(FontVariants.Subscript));
        RegisterFormatting(type, EditingCommands.ToggleSuperscript, static box => box.ToggleScript(FontVariants.Superscript));
        RegisterListCommands(type);
        RegisterTableCommands(type);
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.IncreaseFontSize, Key.OemCloseBrackets, ModifierKeys.Control));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.DecreaseFontSize, Key.OemOpenBrackets, ModifierKeys.Control));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.ToggleBullets, Key.L, ModifierKeys.Control | ModifierKeys.Shift));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.ToggleNumbering, Key.N, ModifierKeys.Control | ModifierKeys.Shift));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.IncreaseIndentation, Key.T, ModifierKeys.Control));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(EditingCommands.DecreaseIndentation, Key.T, ModifierKeys.Control | ModifierKeys.Shift));
        CommandManager.RegisterClassInputBinding(type, new KeyBinding(ApplicationCommands.Redo, Key.Z, ModifierKeys.Control | ModifierKeys.Shift));
    }

    /// <summary>Registers a command that formats the selection of a rich text box that can be edited.</summary>
    /// <param name="type">The control class.</param>
    /// <param name="command">The command.</param>
    /// <param name="format">The formatting.</param>
    private static void RegisterFormatting(Type type, RoutedCommand command, Action<RichTextBox> format) =>
        CommandManager.RegisterClassCommandBinding(
            type,
            new(command, (sender, _) => RunFormatting((RichTextBox)sender, format), static (_, e) => e.CanExecute = true));

    /// <summary>Runs a formatting command when the control can be edited.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="format">The formatting.</param>
    private static void RunFormatting(RichTextBox box, Action<RichTextBox> format)
    {
        if (!box.IsEnabled || box.IsReadOnly || !box.SelectionEnabled)
        {
            return;
        }

        format(box);
    }

    /// <summary>Switches a character format of the selection, or of the typing that follows, between two values.</summary>
    /// <param name="property">The formatting property.</param>
    /// <param name="on">The value that is switched on.</param>
    /// <param name="off">The value that is switched off.</param>
    private void ToggleCharacterFormat(DependencyProperty property, object on, object off) =>
        Selection.ApplyPropertyValue(property, Equals(Selection.GetPropertyValue(property), on) ? off : on);
}

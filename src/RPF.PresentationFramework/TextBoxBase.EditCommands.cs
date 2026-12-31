// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditor.cs.
using System.Windows.Documents;
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <summary>Registers the editing commands that every text editing control of this family handles, and exposes its editing surface to them.</summary>
public abstract partial class TextBoxBase
{
    /// <summary>Gets the editing surface that the shared editing commands work on, or null for a control that has none.</summary>
    internal virtual ITextEditSurface? EditSurface => null;

    /// <summary>Registers the caret movement, selection, typing, undo and clipboard gesture commands of every text editing control of this family.</summary>
    internal static void RegisterEditingCommands()
    {
        TextEditorCommands.RegisterCaretCommands(typeof(TextBoxBase));
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(ApplicationCommands.CorrectionList, OnCorrectionList, OnQueryCorrectionList));
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(ApplicationCommands.Undo, OnUndo, OnQueryUndo));
        CommandManager.RegisterClassCommandBinding(typeof(TextBoxBase), new(ApplicationCommands.Redo, OnRedo, OnQueryRedo));
        CommandManager.RegisterClassInputBinding(typeof(TextBoxBase), new KeyBinding(ApplicationCommands.Undo, Key.Back, ModifierKeys.Alt));
        CommandManager.RegisterClassInputBinding(typeof(TextBoxBase), new KeyBinding(ApplicationCommands.Copy, Key.Insert, ModifierKeys.Control));
        CommandManager.RegisterClassInputBinding(typeof(TextBoxBase), new KeyBinding(ApplicationCommands.Cut, Key.Delete, ModifierKeys.Shift));
        CommandManager.RegisterClassInputBinding(typeof(TextBoxBase), new KeyBinding(ApplicationCommands.Paste, Key.Insert, ModifierKeys.Shift));
    }

    /// <summary>Checks whether a property decides whether an editing command can run.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the commands have to be queried again.</returns>
    private static bool IsCommandStateProperty(DependencyProperty property) =>
        property == IsReadOnlyProperty || property == IsEnabledProperty || property == AcceptsReturnProperty || property == AcceptsTabProperty
        || property == IsUndoEnabledProperty || property == IsReadOnlyCaretVisibleProperty;

    /// <summary>Asks the text service whether the active selection can be reconverted.</summary>
    /// <param name="sender">The editor.</param>
    /// <param name="e">The command query.</param>
    private static void OnQueryCorrectionList(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = ReconvertSelection(Target(sender), false);

    /// <summary>Invokes the text service on the active selection.</summary>
    /// <param name="sender">The editor.</param>
    /// <param name="e">The command data.</param>
    private static void OnCorrectionList(object sender, ExecutedRoutedEventArgs e) => _ = ReconvertSelection(Target(sender), true);

    /// <summary>Only the focused editor owns the selection reported to the native text service.</summary>
    /// <param name="target">The command target.</param>
    /// <param name="reconvert">Whether to execute the request.</param>
    /// <returns>Whether the service accepts the selection.</returns>
    private static bool ReconvertSelection(TextBoxBase target, bool reconvert) =>
        target.IsKeyboardFocused && target is IImeCompositionEditor { CanCompose: true } && TextInputWindowHosts.Find(target)?.ReconvertSelection(reconvert) == true;

    /// <summary>Undoes the latest edit.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnUndo(object sender, ExecutedRoutedEventArgs e)
    {
        var target = Target(sender);
        if (!target.IsEnabled || target.IsReadOnly)
        {
            return;
        }

        _ = target.Undo();
    }

    /// <summary>Reports whether an edit can be undone.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryUndo(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = Target(sender) is { IsUndoEnabled: true, CanUndo: true };

    /// <summary>Redoes the latest undone edit.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnRedo(object sender, ExecutedRoutedEventArgs e)
    {
        var target = Target(sender);
        if (!target.IsEnabled || target.IsReadOnly)
        {
            return;
        }

        _ = target.Redo();
    }

    /// <summary>Reports whether an undone edit can be redone.</summary>
    /// <param name="sender">The text control.</param>
    /// <param name="e">The command data.</param>
    private static void OnQueryRedo(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = Target(sender) is { IsUndoEnabled: true, CanRedo: true };
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the standard application commands, such as Copy, Paste and Save.</summary>
public static class ApplicationCommands
{
    /// <summary>Gets the command that cancels printing.</summary>
    public static RoutedUICommand CancelPrint { get; } = new("Cancel Print", nameof(CancelPrint), typeof(ApplicationCommands), new() { new KeyGesture(Key.Escape) });

    /// <summary>Gets the command that closes the active document or window.</summary>
    public static RoutedUICommand Close { get; } = new("Close", nameof(Close), typeof(ApplicationCommands), new() { new KeyGesture(Key.F4, ModifierKeys.Control) });

    /// <summary>Gets the command that opens a context menu.</summary>
    public static RoutedUICommand ContextMenu { get; } = new("ContextMenu", nameof(ContextMenu), typeof(ApplicationCommands), new() { new KeyGesture(Key.F10, ModifierKeys.Shift) });

    /// <summary>Gets the command that copies the selection.</summary>
    public static RoutedUICommand Copy { get; } = new("Copy", nameof(Copy), typeof(ApplicationCommands), new() { new KeyGesture(Key.C, ModifierKeys.Control) });

    /// <summary>Gets the command that shows the correction list for the selected text.</summary>
    public static RoutedUICommand CorrectionList { get; } = new("CorrectionList", nameof(CorrectionList), typeof(ApplicationCommands), new() { new KeyGesture(Key.Space, ModifierKeys.Control) });

    /// <summary>Gets the command that cuts the selection.</summary>
    public static RoutedUICommand Cut { get; } = new("Cut", nameof(Cut), typeof(ApplicationCommands), new() { new KeyGesture(Key.X, ModifierKeys.Control) });

    /// <summary>Gets the command that deletes the selection.</summary>
    public static RoutedUICommand Delete { get; } = new("Delete", nameof(Delete), typeof(ApplicationCommands), new() { new KeyGesture(Key.Delete) });

    /// <summary>Gets the command that finds text.</summary>
    public static RoutedUICommand Find { get; } = new("Find", nameof(Find), typeof(ApplicationCommands), new() { new KeyGesture(Key.F, ModifierKeys.Control) });

    /// <summary>Gets the command that opens help.</summary>
    public static RoutedUICommand Help { get; } = new("Help", nameof(Help), typeof(ApplicationCommands), new() { new KeyGesture(Key.F1) });

    /// <summary>Gets the command that creates a new document.</summary>
    public static RoutedUICommand New { get; } = new("New", nameof(New), typeof(ApplicationCommands), new() { new KeyGesture(Key.N, ModifierKeys.Control) });

    /// <summary>Gets the placeholder command that marks an operation that is not a command.</summary>
    public static RoutedUICommand NotACommand { get; } = new("NotACommand", nameof(NotACommand), typeof(ApplicationCommands), new());

    /// <summary>Gets the command that opens a document.</summary>
    public static RoutedUICommand Open { get; } = new("Open", nameof(Open), typeof(ApplicationCommands), new() { new KeyGesture(Key.O, ModifierKeys.Control) });

    /// <summary>Gets the command that pastes the clipboard contents.</summary>
    public static RoutedUICommand Paste { get; } = new("Paste", nameof(Paste), typeof(ApplicationCommands), new() { new KeyGesture(Key.V, ModifierKeys.Control) });

    /// <summary>Gets the command that prints the document.</summary>
    public static RoutedUICommand Print { get; } = new("Print", nameof(Print), typeof(ApplicationCommands), new() { new KeyGesture(Key.P, ModifierKeys.Control) });

    /// <summary>Gets the command that previews the printed document.</summary>
    public static RoutedUICommand PrintPreview { get; } = new("Print Preview", nameof(PrintPreview), typeof(ApplicationCommands), new());

    /// <summary>Gets the command that shows the properties of the selection.</summary>
    public static RoutedUICommand Properties { get; } = new("Properties", nameof(Properties), typeof(ApplicationCommands), new());

    /// <summary>Gets the command that redoes the last undone operation.</summary>
    public static RoutedUICommand Redo { get; } = new("Redo", nameof(Redo), typeof(ApplicationCommands), new() { new KeyGesture(Key.Y, ModifierKeys.Control) });

    /// <summary>Gets the command that replaces text.</summary>
    public static RoutedUICommand Replace { get; } = new("Replace", nameof(Replace), typeof(ApplicationCommands), new() { new KeyGesture(Key.H, ModifierKeys.Control) });

    /// <summary>Gets the command that saves the document.</summary>
    public static RoutedUICommand Save { get; } = new("Save", nameof(Save), typeof(ApplicationCommands), new() { new KeyGesture(Key.S, ModifierKeys.Control) });

    /// <summary>Gets the command that saves the document under a new name.</summary>
    public static RoutedUICommand SaveAs { get; } = new("Save As", nameof(SaveAs), typeof(ApplicationCommands), new());

    /// <summary>Gets the command that selects all content.</summary>
    public static RoutedUICommand SelectAll { get; } = new("Select All", nameof(SelectAll), typeof(ApplicationCommands), new() { new KeyGesture(Key.A, ModifierKeys.Control) });

    /// <summary>Gets the command that stops the current operation.</summary>
    public static RoutedUICommand Stop { get; } = new("Stop", nameof(Stop), typeof(ApplicationCommands), new() { new KeyGesture(Key.Escape) });

    /// <summary>Gets the command that undoes the last operation.</summary>
    public static RoutedUICommand Undo { get; } = new("Undo", nameof(Undo), typeof(ApplicationCommands), new() { new KeyGesture(Key.Z, ModifierKeys.Control) });
}

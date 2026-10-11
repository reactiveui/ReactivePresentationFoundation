// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the standard component commands, such as caret movement, selection extension and scrolling.</summary>
public static class ComponentCommands
{
    /// <summary>Gets the command that extends the selection down.</summary>
    public static RoutedUICommand ExtendSelectionDown { get; } = new(
        "Extend Selection Down",
        nameof(ExtendSelectionDown),
        typeof(ComponentCommands),
        new() { new KeyGesture(Key.Down, ModifierKeys.Shift) });

    /// <summary>Gets the command that extends the selection left.</summary>
    public static RoutedUICommand ExtendSelectionLeft { get; } = new(
        "Extend Selection Left",
        nameof(ExtendSelectionLeft),
        typeof(ComponentCommands),
        new() { new KeyGesture(Key.Left, ModifierKeys.Shift) });

    /// <summary>Gets the command that extends the selection right.</summary>
    public static RoutedUICommand ExtendSelectionRight { get; } = new(
        "Extend Selection Right",
        nameof(ExtendSelectionRight),
        typeof(ComponentCommands),
        new() { new KeyGesture(Key.Right, ModifierKeys.Shift) });

    /// <summary>Gets the command that extends the selection up.</summary>
    public static RoutedUICommand ExtendSelectionUp { get; } = new("Extend Selection Up", nameof(ExtendSelectionUp), typeof(ComponentCommands), new() { new KeyGesture(Key.Up, ModifierKeys.Shift) });

    /// <summary>Gets the command that moves the caret down.</summary>
    public static RoutedUICommand MoveDown { get; } = new("Move Down", nameof(MoveDown), typeof(ComponentCommands), new() { new KeyGesture(Key.Down) });

    /// <summary>Gets the command that moves focus back.</summary>
    public static RoutedUICommand MoveFocusBack { get; } = new("Move Focus Back", nameof(MoveFocusBack), typeof(ComponentCommands), new() { new KeyGesture(Key.Tab, ModifierKeys.Shift) });

    /// <summary>Gets the command that moves focus down.</summary>
    public static RoutedUICommand MoveFocusDown { get; } = new("Move Focus Down", nameof(MoveFocusDown), typeof(ComponentCommands), new());

    /// <summary>Gets the command that moves focus forward.</summary>
    public static RoutedUICommand MoveFocusForward { get; } = new("Move Focus Forward", nameof(MoveFocusForward), typeof(ComponentCommands), new() { new KeyGesture(Key.Tab) });

    /// <summary>Gets the command that moves focus one page down.</summary>
    public static RoutedUICommand MoveFocusPageDown { get; } = new("Move Focus Page Down", nameof(MoveFocusPageDown), typeof(ComponentCommands), new());

    /// <summary>Gets the command that moves focus one page up.</summary>
    public static RoutedUICommand MoveFocusPageUp { get; } = new("Move Focus Page Up", nameof(MoveFocusPageUp), typeof(ComponentCommands), new());

    /// <summary>Gets the command that moves focus up.</summary>
    public static RoutedUICommand MoveFocusUp { get; } = new("Move Focus Up", nameof(MoveFocusUp), typeof(ComponentCommands), new());

    /// <summary>Gets the command that moves the caret left.</summary>
    public static RoutedUICommand MoveLeft { get; } = new("Move Left", nameof(MoveLeft), typeof(ComponentCommands), new() { new KeyGesture(Key.Left) });

    /// <summary>Gets the command that moves the caret right.</summary>
    public static RoutedUICommand MoveRight { get; } = new("Move Right", nameof(MoveRight), typeof(ComponentCommands), new() { new KeyGesture(Key.Right) });

    /// <summary>Gets the command that moves the caret to the end of the content.</summary>
    public static RoutedUICommand MoveToEnd { get; } = new("Move To End", nameof(MoveToEnd), typeof(ComponentCommands), new() { new KeyGesture(Key.End) });

    /// <summary>Gets the command that moves the caret to the start of the content.</summary>
    public static RoutedUICommand MoveToHome { get; } = new("Move To Home", nameof(MoveToHome), typeof(ComponentCommands), new() { new KeyGesture(Key.Home) });

    /// <summary>Gets the command that moves the caret one page down.</summary>
    public static RoutedUICommand MoveToPageDown { get; } = new("Move To Page Down", nameof(MoveToPageDown), typeof(ComponentCommands), new() { new KeyGesture(Key.PageDown) });

    /// <summary>Gets the command that moves the caret one page up.</summary>
    public static RoutedUICommand MoveToPageUp { get; } = new("Move To Page Up", nameof(MoveToPageUp), typeof(ComponentCommands), new() { new KeyGesture(Key.PageUp) });

    /// <summary>Gets the command that moves the caret up.</summary>
    public static RoutedUICommand MoveUp { get; } = new("Move Up", nameof(MoveUp), typeof(ComponentCommands), new() { new KeyGesture(Key.Up) });

    /// <summary>Gets the command that scrolls by one line.</summary>
    public static RoutedUICommand ScrollByLine { get; } = new("Scroll By Line", nameof(ScrollByLine), typeof(ComponentCommands), new());

    /// <summary>Gets the command that scrolls one page down.</summary>
    public static RoutedUICommand ScrollPageDown { get; } = new("Scroll Page Down", nameof(ScrollPageDown), typeof(ComponentCommands), new());

    /// <summary>Gets the command that scrolls one page left.</summary>
    public static RoutedUICommand ScrollPageLeft { get; } = new("Scroll Page Left", nameof(ScrollPageLeft), typeof(ComponentCommands), new());

    /// <summary>Gets the command that scrolls one page right.</summary>
    public static RoutedUICommand ScrollPageRight { get; } = new("Scroll Page Right", nameof(ScrollPageRight), typeof(ComponentCommands), new());

    /// <summary>Gets the command that scrolls one page up.</summary>
    public static RoutedUICommand ScrollPageUp { get; } = new("Scroll Page Up", nameof(ScrollPageUp), typeof(ComponentCommands), new());

    /// <summary>Gets the command that extends the selection to the end of the content.</summary>
    public static RoutedUICommand SelectToEnd { get; } = new("Select To End", nameof(SelectToEnd), typeof(ComponentCommands), new() { new KeyGesture(Key.End, ModifierKeys.Shift) });

    /// <summary>Gets the command that extends the selection to the start of the content.</summary>
    public static RoutedUICommand SelectToHome { get; } = new("Select To Home", nameof(SelectToHome), typeof(ComponentCommands), new() { new KeyGesture(Key.Home, ModifierKeys.Shift) });

    /// <summary>Gets the command that extends the selection one page down.</summary>
    public static RoutedUICommand SelectToPageDown { get; } = new(
        "Select To Page Down",
        nameof(SelectToPageDown),
        typeof(ComponentCommands),
        new() { new KeyGesture(Key.PageDown, ModifierKeys.Shift) });

    /// <summary>Gets the command that extends the selection one page up.</summary>
    public static RoutedUICommand SelectToPageUp { get; } = new("Select To Page Up", nameof(SelectToPageUp), typeof(ComponentCommands), new() { new KeyGesture(Key.PageUp, ModifierKeys.Shift) });
}

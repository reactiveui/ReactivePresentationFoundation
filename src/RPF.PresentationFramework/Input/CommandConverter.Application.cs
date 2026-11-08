// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf CommandConverter.cs, licensed under the MIT license.

namespace System.Windows.Input;

/// <summary>Converts command names using standard command lookup.</summary>
public sealed partial class CommandConverter
{
    /// <summary>Looks up a standard Application command.</summary>
    /// <param name="name">The command name.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand? GetApplicationCommand(string name) => name switch
    {
        "Cut" => ApplicationCommands.Cut,
        "Copy" => ApplicationCommands.Copy,
        "Paste" => ApplicationCommands.Paste,
        "Undo" => ApplicationCommands.Undo,
        "Redo" => ApplicationCommands.Redo,
        "Delete" => ApplicationCommands.Delete,
        "Find" => ApplicationCommands.Find,
        "Replace" => ApplicationCommands.Replace,
        "Help" => ApplicationCommands.Help,
        "New" => ApplicationCommands.New,
        "Open" => ApplicationCommands.Open,
        "Save" => ApplicationCommands.Save,
        "SaveAs" => ApplicationCommands.SaveAs,
        "Close" => ApplicationCommands.Close,
        "Print" => ApplicationCommands.Print,
        "CancelPrint" => ApplicationCommands.CancelPrint,
        "PrintPreview" => ApplicationCommands.PrintPreview,
        "Properties" => ApplicationCommands.Properties,
        "ContextMenu" => ApplicationCommands.ContextMenu,
        "CorrectionList" => ApplicationCommands.CorrectionList,
        "SelectAll" => ApplicationCommands.SelectAll,
        "Stop" => ApplicationCommands.Stop,
        "NotACommand" => ApplicationCommands.NotACommand,
        _ => null
    };
}

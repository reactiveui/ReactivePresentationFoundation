// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using AppKit;
using Foundation;
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>Shows file panels on the Cocoa backend that owns the managed windows.</summary>
/// <param name="backend">The active window backend.</param>
/// <param name="createOpenPanel">Optional factory for a specialized open panel.</param>
/// <param name="recordRecent">Optional replacement for the AppKit recent items list.</param>
internal sealed class MacFileDialogService(MacNativeWindowBackend backend, Func<NSOpenPanel>? createOpenPanel = null, Action<string>? recordRecent = null) : IFileDialogService
{
    /// <inheritdoc/>
    public bool Show(
        FileDialog dialog,
        Window? owner,
        Func<string[], int, bool?, Func<string, bool>, Action<string>, bool> acceptSelection,
        CancellationToken ownerClosed)
    {
        if (!NSThread.IsMain)
        {
            throw new InvalidOperationException("A macOS file dialog must be shown on the main thread.");
        }

        NSWindow? parent = null;
        if (owner is not null)
        {
            if (owner.NativeHost is not PlatformWpfWindow host || backend.GetCocoaWindow(host) is not { } window)
            {
                throw new InvalidOperationException("The file dialog owner does not belong to the active Cocoa backend.");
            }

            parent = window;
        }

        if (ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping)
        {
            return false;
        }

        MacWindow.EnsureApplication();
        using var panel = CreatePanel(dialog);
        return Run(panel, dialog, parent, acceptSelection, recordRecent ?? MacJumpListBackend.RecordRecent, ownerClosed);
    }

    /// <summary>Runs the panel and repeats after validation or a veto.</summary>
    /// <param name="panel">The native panel.</param>
    /// <param name="dialog">The model.</param>
    /// <param name="parent">The optional owner.</param>
    /// <param name="acceptSelection">The framework transaction.</param>
    /// <param name="noteRecent">Registers one accepted path.</param>
    /// <param name="ownerClosed">Signals owner closure.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private static bool Run(
        NSSavePanel panel,
        FileDialog dialog,
        NSWindow? parent,
        Func<string[], int, bool?, Func<string, bool>, Action<string>, bool> acceptSelection,
        Action<string> noteRecent,
        CancellationToken ownerClosed)
    {
        Configure(panel, dialog);
        var addToRecent = dialog.AddToRecent;
        using var accessory = new MacFileDialogAccessory(panel, dialog);
        while (!ownerClosed.IsCancellationRequested && !PresentationRuntime.IsDispatcherStopping)
        {
            accessory.Attach();
            var accepted = MacFolderDialog.Run(panel, parent, accessory.ThrowIfFailed, static () => { }, ownerClosed);
            accessory.ThrowIfFailed();
            if (!accepted)
            {
                return false;
            }

            var names = ReadNames(panel);
            if (names.Length == 0)
            {
                return false;
            }

            // The save panel already asked about replacing its own URL. A managed
            // extension or link change can still require a different confirmation.
            var replaced = dialog is SaveFileDialog && File.Exists(names[0]);
            bool Confirm(string text) => (replaced && string.Equals(dialog.FileName, names[0], StringComparison.Ordinal)) ||
                MacMessageBox.Show(parent, text, dialog.Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, MessageBoxOptions.None) == MessageBoxResult.Yes;
            void Warn(string text) => MacMessageBox.Show(parent, text, dialog.Title, MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK, MessageBoxOptions.None);

            if (acceptSelection(names, accessory.FilterIndex, accessory.ReadOnlyChecked, Confirm, Warn))
            {
                return Complete(dialog, addToRecent ? noteRecent : null, ownerClosed);
            }
        }

        return false;
    }

    /// <summary>Registers the accepted files with AppKit unless the owner is closing.</summary>
    /// <param name="dialog">The model with its published selection.</param>
    /// <param name="noteRecent">Registers one path, or null when the caller turned recent items off.</param>
    /// <param name="ownerClosed">Signals owner closure.</param>
    /// <returns>Whether the dialog completed before its owner closed.</returns>
    private static bool Complete(FileDialog dialog, Action<string>? noteRecent, CancellationToken ownerClosed)
    {
        if (ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping)
        {
            return false;
        }

        if (noteRecent is not null)
        {
            // AppKit puts the last registered URL first. Keep the primary selection at the top.
            var names = dialog.FileNames;
            for (var index = names.Length - 1; index >= 0; index--)
            {
                noteRecent(names[index]);
            }
        }

        return true;
    }

    /// <summary>Reads local paths from a completed panel.</summary>
    /// <param name="panel">The accepted panel.</param>
    /// <returns>Selected paths in native order.</returns>
    private static string[] ReadNames(NSSavePanel panel)
    {
        if (panel is NSOpenPanel open)
        {
            return MacFolderDialog.ReadSelection(open);
        }

        return panel.Url?.Path is { } path ? [path] : [];
    }

    /// <summary>Applies the initial options before presenting the panel.</summary>
    /// <param name="panel">The Cocoa panel.</param>
    /// <param name="dialog">The managed settings.</param>
    private static void Configure(NSSavePanel panel, FileDialog dialog)
    {
        panel.Title = dialog.Title;
        panel.Message = dialog.Title;
        panel.ShowsHiddenFiles = dialog.ShowHiddenItems;
        panel.CanCreateDirectories = true;
        if (MacFileFilter.StartDirectory(dialog) is { } directory)
        {
            panel.DirectoryUrl = NSUrl.FromFilename(directory);
        }

        if (panel is NSOpenPanel open && dialog is OpenFileDialog options)
        {
            open.CanChooseDirectories = false;
            open.CanChooseFiles = true;
            open.AllowsMultipleSelection = options.Multiselect;
            open.ResolvesAliases = options.DereferenceLinks;
        }
        else
        {
            panel.AllowsOtherFileTypes = true;
        }

        panel.NameFieldStringValue = Path.GetFileName(dialog.FileName);
    }

    /// <summary>Creates the appropriate AppKit panel.</summary>
    /// <param name="dialog">The requested dialog.</param>
    /// <returns>A new open or save panel.</returns>
    private NSSavePanel CreatePanel(FileDialog dialog) => dialog is OpenFileDialog ? createOpenPanel?.Invoke() ?? NSOpenPanel.OpenPanel : NSSavePanel.SavePanel;
}

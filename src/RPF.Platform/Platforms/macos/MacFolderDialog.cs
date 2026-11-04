// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Threading;
using AppKit;
using Foundation;
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>Shows a Cocoa folder picker while continuing the RPF dispatcher.</summary>
internal static class MacFolderDialog
{
    /// <summary>The event-pump interval in milliseconds.</summary>
    private const int PumpInterval = 10;

    /// <summary>Limits managed work performed by one native modal timer tick.</summary>
    private const int ModalOperationBurst = 32;

    /// <summary>The folder locations accepted for explicit client identifiers.</summary>
    private static readonly FolderDialogHistory History = new(new DialogClientStateStore());

    /// <summary>Shows the picker and publishes each complete selection for acceptance.</summary>
    /// <param name="model">The dialog options.</param>
    /// <param name="owner">The optional Cocoa owner.</param>
    /// <param name="tryAccept">The transaction that publishes and validates a selection.</param>
    /// <param name="ownerClosed">The token signalled when the managed owner commits to closing.</param>
    /// <returns>Whether a selection was accepted.</returns>
    internal static bool Show(OpenFolderDialog model, NSWindow? owner, Func<string[], bool> tryAccept, CancellationToken ownerClosed)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(tryAccept);
        if (!NSThread.IsMain)
        {
            throw new InvalidOperationException("A macOS folder dialog must be shown on the main thread.");
        }

        if (ownerClosed.IsCancellationRequested)
        {
            return false;
        }

        MacWindow.EnsureApplication();
        using var panel = NSOpenPanel.OpenPanel;
        var dereferenceLinks = model.DereferenceLinks;
        panel.CanChooseDirectories = true;
        panel.CanChooseFiles = false;
        panel.AllowsMultipleSelection = model.Multiselect;
        panel.ResolvesAliases = dereferenceLinks;
        panel.ShowsHiddenFiles = model.ShowHiddenItems;
        panel.Title = model.Title;

        var client = model.ClientGuid;
        var directory = InitialDirectory(model, client);

        if (directory is not null)
        {
            panel.DirectoryUrl = NSUrl.FromFilename(directory);
        }

        var places = FolderDialogPlaces.Resolve(model.CustomPlaces);
        using var accessory = new MacFolderDialogAccessory(panel, model.FolderName, directory, places, model.Multiselect, model.RootDirectory, model.ShowHiddenItems);

        while (!ownerClosed.IsCancellationRequested)
        {
            accessory.Attach();
            var accepted = Run(panel, owner, accessory, ownerClosed);
            accessory.ThrowIfFailed();
            if (!accepted || ownerClosed.IsCancellationRequested)
            {
                return false;
            }

            if (!accessory.TryResolve(out var names))
            {
                if (ownerClosed.IsCancellationRequested)
                {
                    return false;
                }

                ShowValidationAlert(ownerClosed);
                continue;
            }

            FolderDialogSelection.ResolveLinks(names, dereferenceLinks);
            if (History.TryAccept(client, names, tryAccept, ownerClosed))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the complete set of selected local paths from the panel.</summary>
    /// <param name="panel">The completed panel.</param>
    /// <returns>The selected filesystem paths.</returns>
    internal static string[] ReadSelection(NSOpenPanel panel)
    {
        var urls = panel.Urls ?? [];
        var names = new string[urls.Length];
        for (var index = 0; index < urls.Length; index++)
        {
            names[index] = urls[index].Path ?? throw new InvalidOperationException("The selected Cocoa URL is not a filesystem path.");
        }

        return names;
    }

    /// <summary>Chooses the first available directory hint.</summary>
    /// <param name="model">The folder dialog options.</param>
    /// <param name="client">The identifier captured when configuring the dialog.</param>
    /// <returns>An existing initial directory, or null.</returns>
    private static string? InitialDirectory(OpenFolderDialog model, Guid? client) =>
        History.ChooseInitial(client, model.InitialDirectory, model.DefaultDirectory);

    /// <summary>Shows an application-modal error while servicing managed dispatcher work.</summary>
    /// <param name="ownerClosed">The token signalled when the managed owner commits to closing.</param>
    private static void ShowValidationAlert(CancellationToken ownerClosed)
    {
        if (ownerClosed.IsCancellationRequested)
        {
            return;
        }

        using var alert = new NSAlert { MessageText = "Path does not exist." };
        var application = NSApplication.SharedApplication;
        var window = alert.Window;
        var pump = new FolderDialogModalPump(
            () => application.ModalWindow?.Handle == window.Handle,
            static () => PresentationRuntime.PumpNativeModalDispatcher(ModalOperationBurst),
            application.AbortModal,
            ownerClosed);
        using var timer = NSTimer.CreateRepeatingTimer(TimeSpan.FromMilliseconds(PumpInterval), _ => pump.Tick());
        NSRunLoop.Main.AddTimer(timer, NSRunLoopMode.ModalPanel);
        try
        {
            _ = alert.RunModal();
        }
        finally
        {
            timer.Invalidate();
        }

        pump.ThrowIfFailed();
    }

    /// <summary>Runs a panel without starving the managed dispatcher.</summary>
    /// <param name="panel">The configured panel.</param>
    /// <param name="owner">The optional sheet owner.</param>
    /// <param name="accessory">The accessory whose native callbacks can report failures.</param>
    /// <param name="ownerClosed">The token signalled when the managed owner commits to closing.</param>
    /// <returns>Whether the user selected the accept button.</returns>
    private static bool Run(NSOpenPanel panel, NSWindow? owner, MacFolderDialogAccessory accessory, CancellationToken ownerClosed)
    {
        if (owner is null)
        {
            return RunApplicationModal(panel, accessory, ownerClosed);
        }

        using var sheetFrame = new FolderDialogSheetFrame();
        var frame = sheetFrame.Frame;
        var completion = new FolderDialogCompletion(() => frame.Continue = false);
        using var registration = ownerClosed.Register(static state => ((DispatcherFrame)state!).Continue = false, frame);
        void Complete(nint result) => completion.Complete(result == (nint)NSModalResponse.OK);

        var pump = new FolderDialogModalPump(
            static () => true,
            () => PumpPanel(accessory, completion, ownerClosed),
            () => frame.Continue = false,
            ownerClosed);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        var started = false;
        timer.Tick += (_, _) => pump.Tick();
        try
        {
            if (ownerClosed.IsCancellationRequested)
            {
                return false;
            }

            started = true;
            panel.BeginSheet(owner, Complete);

            sheetFrame.Run(timer);

            // AppKit may still show a completed sheet until it is explicitly ordered out.
            var accepted = completion.Finish(() => panel.OrderOut(null));
            pump.ThrowIfFailed();
            return accepted && !ownerClosed.IsCancellationRequested;
        }
        finally
        {
            timer.Stop();
            if (started && !completion.Completed)
            {
                try
                {
                    panel.Cancel(panel);
                }
                finally
                {
                    panel.OrderOut(null);
                }
            }
        }
    }

    /// <summary>Runs an ownerless panel in AppKit's application-modal event loop.</summary>
    /// <param name="panel">The configured panel.</param>
    /// <param name="accessory">The panel accessory.</param>
    /// <param name="ownerClosed">The cancellation signal.</param>
    /// <returns>Whether the panel was accepted.</returns>
    private static bool RunApplicationModal(NSOpenPanel panel, MacFolderDialogAccessory accessory, CancellationToken ownerClosed)
    {
        if (ownerClosed.IsCancellationRequested)
        {
            return false;
        }

        var application = NSApplication.SharedApplication;
        var work = new FolderDialogModalPanelWork(
            accessory.ThrowIfFailed,
            static () => PresentationRuntime.PumpNativeModalDispatcher(ModalOperationBurst),
            accessory.PumpRootProbe,
            ownerClosed);
        var pump = new FolderDialogModalPump(
            () => application.ModalWindow?.Handle == panel.Handle,
            work.Run,
            application.AbortModal,
            ownerClosed);
        using var timer = NSTimer.CreateRepeatingTimer(TimeSpan.FromMilliseconds(PumpInterval), _ => pump.Tick());
        NSRunLoop.Main.AddTimer(timer, NSRunLoopMode.ModalPanel);
        nint response;
        try
        {
            response = panel.RunModal();
        }
        finally
        {
            timer.Invalidate();
            panel.OrderOut(null);
        }

        pump.ThrowIfFailed();
        return response == (nint)NSModalResponse.OK && !ownerClosed.IsCancellationRequested;
    }

    /// <summary>Processes one panel tick and delivers a pending root check.</summary>
    /// <param name="accessory">The panel accessory.</param>
    /// <param name="completion">The native panel completion.</param>
    /// <param name="ownerClosed">The owner closure signal.</param>
    private static void PumpPanel(MacFolderDialogAccessory accessory, FolderDialogCompletion completion, CancellationToken ownerClosed)
    {
        accessory.ThrowIfFailed();
        PresentationRuntime.PumpApplicationWindows();
        MacWindow.PumpEvents();
        accessory.ThrowIfFailed();
        if (completion.Completed || ownerClosed.IsCancellationRequested)
        {
            return;
        }

        accessory.PumpRootProbe();
    }
}

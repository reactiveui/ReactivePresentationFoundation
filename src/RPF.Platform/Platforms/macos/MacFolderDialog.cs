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
        var options = new StartupOptions(model.DereferenceLinks, model.Multiselect, model.ShowHiddenItems, model.Title, model.FolderName, model.RootDirectory, model.ClientGuid);
        var snapshot = FolderDialogPreflightSnapshot.CaptureForDeferredPlaces(options.Client, model.InitialDirectory, model.DefaultDirectory);
        var request = new FolderDialogStartupRequest(
            snapshot,
            options.RootDirectory,
            options.FolderName,
            () => model.CustomPlaces,
            History,
            ready => FolderDialogStartupWait.Run(ready, () => PumpStartup(ownerClosed), ownerClosed),
            ownerClosed) { StopRequested = static () => PresentationRuntime.IsDispatcherStopping };
        if (!FolderDialogStartupPreparation.Run(request, out var prepared, out var root) || prepared is null || ownerClosed.IsCancellationRequested)
        {
            return false;
        }

        return ShowPrepared(model, options, prepared, root, owner, tryAccept, ownerClosed);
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

    /// <summary>Shows the panel using startup values captured before dispatcher reentry.</summary>
    /// <param name="model">The dialog whose accepted selection is finalized.</param>
    /// <param name="options">The captured managed options.</param>
    /// <param name="prepared">The resolved initial folder and shortcuts.</param>
    /// <param name="root">The prepared navigation root, if available.</param>
    /// <param name="owner">The optional Cocoa owner.</param>
    /// <param name="tryAccept">The managed acceptance callback.</param>
    /// <param name="ownerClosed">The committed owner-closure token.</param>
    /// <returns>Whether a selection was accepted.</returns>
    private static bool ShowPrepared(
        OpenFolderDialog model,
        StartupOptions options,
        FolderDialogPreflightResult prepared,
        string? root,
        NSWindow? owner,
        Func<string[], bool> tryAccept,
        CancellationToken ownerClosed)
    {
        using var panel = NSOpenPanel.OpenPanel;
        panel.CanChooseDirectories = true;
        panel.CanChooseFiles = false;
        panel.CanCreateDirectories = true;
        panel.AllowsMultipleSelection = options.Multiselect;
        panel.ResolvesAliases = options.DereferenceLinks;
        panel.ShowsHiddenFiles = options.ShowHiddenItems;
        panel.Title = options.Title;
        var directory = prepared.InitialDirectory;

        if (directory is not null)
        {
            panel.DirectoryUrl = NSUrl.FromFilename(directory);
        }

        using var accessory = new MacFolderDialogAccessory(panel, options.FolderName, directory, prepared.Places, options.Multiselect, root);

        while (!ownerClosed.IsCancellationRequested)
        {
            accessory.Attach();
            var accepted = Run(panel, owner, accessory, ownerClosed);
            accessory.ThrowIfFailed();
            if (!accepted || ownerClosed.IsCancellationRequested)
            {
                return false;
            }

            if (!ResolveSelection(accessory, options.DereferenceLinks, ownerClosed, out var valid, out var names))
            {
                return false;
            }

            if (!valid)
            {
                if (ownerClosed.IsCancellationRequested)
                {
                    return false;
                }

                ShowValidationAlert(ownerClosed);
                continue;
            }

            if (!FolderDialogHistory.TryPublish(names, tryAccept, ownerClosed))
            {
                continue;
            }

            return PresentationRuntime.CompleteFolderDialogSelection(model, () => CommitAcceptedSelection(options.Client, names, ownerClosed));
        }

        return false;
    }

    /// <summary>Resolves captured selection state on a bounded worker while pumping the owner thread.</summary>
    /// <param name="accessory">The AppKit-owned selection state.</param>
    /// <param name="dereferenceLinks">Whether selected links are resolved.</param>
    /// <param name="ownerClosed">The committed owner closure token.</param>
    /// <param name="valid">Whether the completed selection is valid.</param>
    /// <param name="names">The resolved paths.</param>
    /// <returns>Whether validation completed before closure or shutdown.</returns>
    private static bool ResolveSelection(MacFolderDialogAccessory accessory, bool dereferenceLinks, CancellationToken ownerClosed, out bool valid, out string[] names)
    {
        valid = false;
        names = [];
        while (!ownerClosed.IsCancellationRequested)
        {
            var snapshot = accessory.CaptureAcceptance();
            using var probe = new FolderDialogAcceptanceProbe(
                cancelled =>
                {
                    var resolved = snapshot.State.TryResolveCancellable(snapshot.Folder, snapshot.Selection, cancelled, out var paths);
                    return (resolved, paths);
                },
                dereferenceLinks);
            if (!FolderDialogAcceptanceWait.Run(
                probe,
                () => accessory.IsCurrentAcceptance(snapshot),
                () => PumpStartup(ownerClosed),
                ownerClosed,
                out var stale,
                out var resultValid,
                out var resultNames))
            {
                return false;
            }

            if (stale)
            {
                continue;
            }

            if (!accessory.TryApplyAcceptance(snapshot))
            {
                continue;
            }

            valid = resultValid;
            names = resultNames;
            return true;
        }

        return false;
    }

    /// <summary>Waits responsively for accepted history to be persisted.</summary>
    /// <param name="client">The captured client identifier.</param>
    /// <param name="names">The accepted paths.</param>
    /// <param name="ownerClosed">The committed owner closure token.</param>
    /// <returns>Whether the commit completed before closure or dispatcher shutdown.</returns>
    private static bool CommitAcceptedSelection(Guid? client, string[] names, CancellationToken ownerClosed)
    {
        if (client is not Guid value || names.Length == 0)
        {
            return true;
        }

        using var commit = new FolderDialogHistoryCommit(History.Remember, value, names[0]);
        return FolderDialogStartupWait.Run(commit.TryTake, () => PumpStartup(ownerClosed), ownerClosed);
    }

    /// <summary>Services platform events while startup filesystem work is pending.</summary>
    /// <param name="ownerClosed">Signals committed owner closure.</param>
    private static void PumpStartup(CancellationToken ownerClosed)
    {
        using var scope = BoundedNativeEventPump.EnterStopScope(
            () => ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping,
            static () => PresentationRuntime.DispatcherFrameDepth);
        PresentationRuntime.PumpApplicationWindows();
        if (ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping)
        {
            return;
        }

        MacWindow.PumpEvents();
    }

    /// <summary>Shows an application-modal error while servicing managed dispatcher work.</summary>
    /// <param name="ownerClosed">The token signalled when the managed owner commits to closing.</param>
    private static void ShowValidationAlert(CancellationToken ownerClosed)
    {
        if (ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping)
        {
            return;
        }

        using var alert = new NSAlert { MessageText = FolderDialogText.Warning(typeof(OpenFolderDialog).Assembly) };
        var application = NSApplication.SharedApplication;
        var window = alert.Window;
        var pump = new FolderDialogModalPump(
            () => application.ModalWindow?.Handle == window.Handle,
            () => PresentationRuntime.PumpNativeModalDispatcher(ModalOperationBurst, ownerClosed),
            application.AbortModal,
            ownerClosed,
            static () => PresentationRuntime.IsDispatcherStopping);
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
            CreateSheetWork(accessory, completion, ownerClosed),
            () => frame.Continue = false,
            ownerClosed);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        var started = false;
        void Begin()
        {
            started = true;
            panel.BeginSheet(owner, Complete);
        }

        timer.Tick += (_, _) => pump.Tick();
        try
        {
            if (!sheetFrame.TryBegin(Begin, ownerClosed))
            {
                return false;
            }

            sheetFrame.Run(timer);

            // AppKit may still show a completed sheet until it is explicitly ordered out.
            var accepted = completion.Finish(() => panel.OrderOut(null));
            pump.ThrowIfFailed();
            return accepted && !ownerClosed.IsCancellationRequested && !PresentationRuntime.IsDispatcherStopping;
        }
        finally
        {
            timer.Stop();
            completion.Cleanup(started, () => panel.Cancel(panel), () => panel.OrderOut(null));
        }
    }

    /// <summary>Creates the scoped work slice used by an owned sheet.</summary>
    /// <param name="accessory">The accessory whose callbacks can report failures.</param>
    /// <param name="completion">The sheet completion state.</param>
    /// <param name="ownerClosed">The owner closure signal.</param>
    /// <returns>The guarded work callback.</returns>
    private static Action CreateSheetWork(MacFolderDialogAccessory accessory, FolderDialogCompletion completion, CancellationToken ownerClosed)
    {
        bool ShouldStop()
        {
            accessory.ThrowIfFailed();
            return completion.Completed || ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping;
        }

        var work = new FolderDialogModalPanelWork(
            accessory.ThrowIfFailed,
            static () => PresentationRuntime.PumpApplicationWindows(),
            accessory.PumpRootProbe,
            ownerClosed,
            ShouldStop,
            static () => MacWindow.PumpEvents());
        void PumpSheetWork()
        {
            using var scope = BoundedNativeEventPump.EnterStopScope(ShouldStop, static () => PresentationRuntime.DispatcherFrameDepth);
            work.Run();
        }

        return PumpSheetWork;
    }

    /// <summary>Runs an ownerless panel in AppKit's application-modal event loop.</summary>
    /// <param name="panel">The configured panel.</param>
    /// <param name="accessory">The panel accessory.</param>
    /// <param name="ownerClosed">The cancellation signal.</param>
    /// <returns>Whether the panel was accepted.</returns>
    private static bool RunApplicationModal(NSOpenPanel panel, MacFolderDialogAccessory accessory, CancellationToken ownerClosed)
    {
        if (ownerClosed.IsCancellationRequested || PresentationRuntime.IsDispatcherStopping)
        {
            return false;
        }

        var application = NSApplication.SharedApplication;
        var work = new FolderDialogModalPanelWork(
            accessory.ThrowIfFailed,
            () => PresentationRuntime.PumpNativeModalDispatcher(ModalOperationBurst, accessory.ThrowIfFailed, ownerClosed),
            accessory.PumpRootProbe,
            ownerClosed,
            static () => PresentationRuntime.IsDispatcherStopping);
        var pump = new FolderDialogModalPump(
            () => application.ModalWindow?.Handle == panel.Handle,
            work.Run,
            application.AbortModal,
            ownerClosed,
            static () => PresentationRuntime.IsDispatcherStopping);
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
        return response == (nint)NSModalResponse.OK && !ownerClosed.IsCancellationRequested && !PresentationRuntime.IsDispatcherStopping;
    }

    /// <summary>Options captured before startup can pump dispatcher work.</summary>
    /// <param name="DereferenceLinks">Whether directory links are resolved.</param>
    /// <param name="Multiselect">Whether multiple folders may be selected.</param>
    /// <param name="ShowHiddenItems">Whether hidden folders are shown.</param>
    /// <param name="Title">The panel title.</param>
    /// <param name="FolderName">The initial name entry.</param>
    /// <param name="RootDirectory">The optional navigation root.</param>
    /// <param name="Client">The captured history client.</param>
    private sealed record StartupOptions(bool DereferenceLinks, bool Multiselect, bool ShowHiddenItems, string Title, string FolderName, string RootDirectory, Guid? Client);
}

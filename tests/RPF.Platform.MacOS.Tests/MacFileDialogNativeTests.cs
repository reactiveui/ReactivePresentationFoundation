// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using AppKit;
using Foundation;
using Microsoft.Win32;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Drives real file panels on the AppKit thread without posting system input.</summary>
[NotInParallel]
public sealed class MacFileDialogNativeTests
{
    /// <summary>The first local file.</summary>
    private const string FirstName = "a.txt";

    /// <summary>The second local file.</summary>
    private const string SecondName = "b.md";

    /// <summary>The one-based all-files menu index.</summary>
    private const int AllFiles = 2;

    /// <summary>Cancellation leaves the original file and filter intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelOpen()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var dialog = new OpenFileDialog { FileName = "before", Filter = "Notes|*.txt|Everything|*.*", FilterIndex = AllFiles };
            var accepted = Drive(dialog, static panel => panel.Cancel(panel));
            return (accepted, dialog.FileName, dialog.FilterIndex);
        });
        await Assert.That(result.accepted).IsFalse();
        await Assert.That(result.FileName).IsEqualTo("before");
        await Assert.That(result.FilterIndex).IsEqualTo(AllFiles);
    }

    /// <summary>Retries a vetoed save and adds the requested extension before FileOk.</summary>
    /// <param name="veto">Whether to reject the first selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SaveWithExtension(bool veto)
    {
        const int RetryCount = 2;
        var result = await AppKitThread.RunAsync(() =>
        {
            var name = Guid.NewGuid().ToString("N");
            var dialog = new SaveFileDialog { InitialDirectory = Environment.CurrentDirectory, FileName = name, DefaultExt = ".txt", CreateTestFile = false };
            var attempts = 0;
            var observed = string.Empty;
            dialog.FileOk += (_, args) =>
            {
                observed = dialog.SafeFileName;
                attempts++;
                args.Cancel = veto && attempts == 1;
            };
            var accepted = Drive(dialog, static _ => NSApplication.SharedApplication.StopModalWithCode((nint)NSModalResponse.OK));
            return (accepted, attempts, observed, dialog.SafeFileName, Expected: $"{name}.txt");
        });
        await Assert.That(result.accepted).IsTrue();
        await Assert.That(result.attempts).IsEqualTo(veto ? RetryCount : 1);
        await Assert.That(result.observed).IsEqualTo(result.Expected);
        await Assert.That(result.SafeFileName).IsEqualTo(result.Expected);
    }

    /// <summary>Changes the popup, selects two local files and submits a read-only choice.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpenMultipleFiles()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var folder = Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, Guid.NewGuid().ToString("N")));
            try
            {
                File.WriteAllText(Path.Combine(folder.FullName, FirstName), "a");
                File.WriteAllText(Path.Combine(folder.FullName, SecondName), "b");
                var dialog = new OpenFileDialog
                {
                    InitialDirectory = folder.FullName,
                    Filter = "Text|*.txt;*.md|All|*.*",
                    ShowReadOnly = true,
                    Multiselect = true,
                    ShowHiddenItems = true,
                    DereferenceLinks = false,
                };
                var changed = false;
                var configured = false;
                void Respond(NSSavePanel panel)
                {
                    var open = (NSOpenPanel)panel;
                    configured = open.AllowsMultipleSelection && open.ShowsHiddenFiles && !open.ResolvesAliases && open.AllowedContentTypes.Length == 2;
                    var controls = open.AccessoryView!.Subviews;
                    var menu = (NSPopUpButton)controls[0];
                    menu.SelectItem(1);
                    _ = menu.SendAction(menu.Action!, menu.Target!);
                    ((NSButton)controls[1]).State = NSCellStateValue.On;
                    changed = open.AllowedContentTypes.Length == 0;
                    NSApplication.SharedApplication.StopModalWithCode((nint)NSModalResponse.OK);
                }

                var accepted = Drive(dialog, Respond, () => new SelectedFilesPanel(folder.FullName));
                return (accepted, configured, changed, dialog.SafeFileNames, dialog.FilterIndex, dialog.ReadOnlyChecked);
            }
            finally
            {
                folder.Delete(true);
            }
        });
        await Assert.That(result.configured).IsTrue();
        await Assert.That(result.changed).IsTrue();
        await Assert.That(result.accepted).IsTrue();
        const int FileCount = 2;
        await Assert.That(result.SafeFileNames.Length).IsEqualTo(FileCount);
        await Assert.That(result.SafeFileNames).Contains(FirstName);
        await Assert.That(result.SafeFileNames).Contains(SecondName);
        await Assert.That(result.FilterIndex).IsEqualTo(AllFiles);
        await Assert.That(result.ReadOnlyChecked).IsTrue();
    }

    /// <summary>Registers accepted files last to first when recent items are on, as AppKit lists the newest first.</summary>
    /// <param name="enabled">Whether the dialog adds its selection to the recent items.</param>
    /// <param name="expected">The registered names in order.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, $"{SecondName}|{FirstName}")]
    [Arguments(false, "")]
    public async Task AcceptedFilesReachRecentItems(bool enabled, string expected)
    {
        var result = await AppKitThread.RunAsync(() =>
        {
            var folder = Directory.CreateTempSubdirectory("rpf-recent-");
            try
            {
                File.WriteAllText(Path.Combine(folder.FullName, FirstName), "a");
                File.WriteAllText(Path.Combine(folder.FullName, SecondName), "b");
                var recent = new List<string>();
                var dialog = new OpenFileDialog { InitialDirectory = folder.FullName, Multiselect = true, AddToRecent = enabled };
                var accepted = Drive(
                    dialog,
                    static _ => NSApplication.SharedApplication.StopModalWithCode((nint)NSModalResponse.OK),
                    () => new SelectedFilesPanel(folder.FullName),
                    path => recent.Add(Path.GetFileName(path)));
                return (accepted, Names: string.Join('|', recent));
            }
            finally
            {
                folder.Delete(true);
            }
        });
        await Assert.That(result.accepted).IsTrue();
        await Assert.That(result.Names).IsEqualTo(expected);
    }

    /// <summary>Installs a scoped service and bounds the native modal interaction.</summary>
    /// <param name="dialog">The public dialog under test.</param>
    /// <param name="respond">The action to take on the current panel.</param>
    /// <param name="createOpenPanel">The optional panel factory.</param>
    /// <param name="recordRecent">The optional observer of recent items. Tests never change the list of the user.</param>
    /// <returns>The managed dialog result.</returns>
    private static bool Drive(FileDialog dialog, Action<NSSavePanel> respond, Func<NSOpenPanel>? createOpenPanel = null, Action<string>? recordRecent = null)
    {
        const int PollMilliseconds = 300;
        const int MaxTicks = 24;
        var previous = PresentationRuntime.FileDialogService;
        var ticks = 0;
        var guard = new FolderDialogCallbackGuard();
        using var timer = NSTimer.CreateRepeatingTimer(TimeSpan.FromMilliseconds(PollMilliseconds), _ =>
        {
            var app = NSApplication.SharedApplication;
            ticks++;
            if (ticks > MaxTicks)
            {
                app.AbortModal();
            }
            else if (app.ModalWindow is NSSavePanel panel)
            {
                guard.Run(() => respond(panel));
            }
        });
        NSRunLoop.Main.AddTimer(timer, NSRunLoopMode.ModalPanel);
        try
        {
            using var backend = new MacNativeWindowBackend();
            PresentationRuntime.FileDialogService = new MacFileDialogService(backend, createOpenPanel, recordRecent ?? (static _ => { }));
            var accepted = dialog.ShowDialog();
            guard.ThrowIfFailed();
            return accepted == true;
        }
        finally
        {
            timer.Invalidate();
            PresentationRuntime.FileDialogService = previous;
        }
    }

    /// <summary>Supplies the read-only URLs that the out-of-process file browser normally sets.</summary>
    /// <param name="folder">The folder containing both local files.</param>
    private sealed class SelectedFilesPanel(string folder) : NSOpenPanel
    {
        /// <inheritdoc/>
        public override NSUrl[] Urls => [NSUrl.FromFilename(Path.Combine(folder, FirstName)), NSUrl.FromFilename(Path.Combine(folder, SecondName))];
    }
}

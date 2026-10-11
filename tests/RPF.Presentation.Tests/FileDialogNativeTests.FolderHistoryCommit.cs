// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks dispatcher work and owner closure during accepted folder history persistence.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedFolderHistoryCommit()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-history-commit-");
        try
        {
            var selected = Directory.CreateDirectory(Path.Combine(root.FullName, "selected")).FullName;
            var nested = Directory.CreateDirectory(Path.Combine(root.FullName, "nested")).FullName;
            var file = Path.Combine(nested, "selected.txt");
            File.Create(file).Dispose();
            var accepted = RunOnGtkWorker(() => new FolderHistoryScenario(root.FullName, selected, nested, closeOwner: false).Run());
            var closed = RunOnGtkWorker(() => new FolderHistoryScenario(root.FullName, selected, nested, closeOwner: true).Run());
            var shared = RunOnGtkWorker(() => new FolderHistoryScenario(root.FullName, selected, nested, closeOwner: false, sharedFile: file).Run());

            await Assert.That(accepted.Committed).IsTrue();
            await Assert.That(accepted.PumpedWhileBlocked).IsTrue();
            await Assert.That(accepted.ChooserHidden).IsTrue();
            await Assert.That(accepted.OffOwnerThread).IsTrue();
            await Assert.That(accepted.NestedCommitted).IsTrue();
            await Assert.That(accepted.NestedWriteAfterOuter).IsFalse();
            await Assert.That(accepted.NestedWrite).IsEqualTo(nested);
            await Assert.That(accepted.PendingAtReturn).IsFalse();
            await Assert.That(accepted.WrittenPath).IsEqualTo(selected);

            await Assert.That(closed.Committed).IsFalse();
            await Assert.That(closed.PumpedWhileBlocked).IsTrue();
            await Assert.That(closed.ChooserHidden).IsTrue();
            await Assert.That(closed.OffOwnerThread).IsTrue();
            await Assert.That(closed.PendingAtReturn).IsTrue();
            await Assert.That(closed.WrittenPath).IsEqualTo(selected);

            await Assert.That(shared.Committed).IsTrue();
            await Assert.That(shared.PumpedWhileBlocked).IsTrue();
            await Assert.That(shared.ChooserHidden).IsTrue();
            await Assert.That(shared.NestedCommitted).IsTrue();
            await Assert.That(shared.NestedPumpedWhileBlocked).IsTrue();
            await Assert.That(shared.NestedWriteAfterOuter).IsTrue();
            await Assert.That(shared.NestedWrite).IsEqualTo(nested);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Creates a native chooser with a controlled client history writer.</summary>
    /// <param name="model">The file or folder chooser options.</param>
    /// <param name="write">The controlled history writer.</param>
    /// <param name="owner">The managed owner used for the close notification.</param>
    /// <returns>The native chooser backend.</returns>
    private static IDisposable CreateFolderHistoryBackend(CommonItemDialog model, Action<Guid, string> write, Window? owner)
    {
        typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(model, owner);
        return (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, null, null, write], null)!;
    }

    /// <summary>Releases a folder writer only after the nested file chooser starts pumping its commit.</summary>
    /// <param name="client">The shared client identifier.</param>
    /// <param name="file">The file to select.</param>
    /// <param name="write">The controlled file history writer.</param>
    /// <param name="outerFinished">Whether the folder history write has finished.</param>
    /// <param name="releaseOuter">Releases the blocked folder history writer.</param>
    /// <returns>The result and whether the nested dispatcher advanced while waiting.</returns>
    private static (bool Committed, bool PumpedWhileBlocked) DriveSharedFileHistoryCommit(Guid client, string file, Action<Guid, string> write, Func<bool> outerFinished, Action releaseOuter)
    {
        var model = new OpenFileDialog { FileName = file, ClientGuid = client, AddToRecent = false };
        using var backend = CreateFolderHistoryBackend(model, write, owner: null);
        nint chooser = 0;
        var pumpedWhileBlocked = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            if (pumpedWhileBlocked || chooser == 0 || NativeMethods.Visible(chooser) != 0 || outerFinished())
            {
                return;
            }

            pumpedWhileBlocked = true;
            releaseOuter();
        };

        timer.Start();
        try
        {
            var committed = DriveFolderHistoryCommit(backend, file, window => chooser = window);
            return (committed, pumpedWhileBlocked);
        }
        finally
        {
            timer.Stop();
        }
    }

    /// <summary>Accepts a real chooser selection and persists the captured paths.</summary>
    /// <param name="backend">The chooser backend.</param>
    /// <param name="selected">The expected folder selection.</param>
    /// <param name="observe">An optional observer for the visible chooser handle.</param>
    /// <param name="isWriting">Whether the chooser has already begun persistence.</param>
    /// <returns>Whether the accepted selection completed persistence.</returns>
    private static bool DriveFolderHistoryCommit(IDisposable backend, string selected, Action<nint>? observe = null, Func<bool>? isWriting = null) =>
        Drive(
            () => (bool)InvokeBackend(backend, "Show")! &&
                (bool)InvokeBackend(backend, "RememberAcceptedSelection", Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!)!,
            (window, message, tick) =>
            {
                if (message || isWriting?.Invoke() == true)
                {
                    return;
                }

                observe?.Invoke(window);
                SelectFolderWhenLoaded(window, tick, selected);
            });

    /// <summary>Coordinates a blocked writer and the GTK dispatcher on separate threads.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="selected">The outer selection.</param>
    /// <param name="nested">The independent reentrant selection.</param>
    /// <param name="closeOwner">Whether to close the owner with the write still held.</param>
    /// <param name="sharedFile">An optional file selection sharing the outer client.</param>
    private sealed class FolderHistoryScenario(string root, string selected, string nested, bool closeOwner, string? sharedFile = null)
    {
        /// <summary>Maximum time to wait for the controlled writer.</summary>
        private static readonly TimeSpan WriterTimeout = TimeSpan.FromMilliseconds(MaximumTicks * TickMilliseconds);

        /// <summary>The thread that drives the GTK dispatcher.</summary>
        private readonly Thread _ownerThread = Thread.CurrentThread;

        /// <summary>The owner used by the close scenario.</summary>
        private readonly Window? _owner = closeOwner ? new Window() : null;

        /// <summary>The identifier used to share history between choosers.</summary>
        private readonly Guid _client = Guid.NewGuid();

        /// <summary>The thread that started the outer write.</summary>
        private Thread? _writerThread;

        /// <summary>The visible outer chooser handle captured during selection.</summary>
        private nint _chooser;

        /// <summary>Whether the outer writer entered.</summary>
        private int _started;

        /// <summary>Whether the outer writer may finish.</summary>
        private int _released;

        /// <summary>Whether the outer writer has finished.</summary>
        private int _finished;

        /// <summary>Gets whether the outer selection committed.</summary>
        internal bool Committed { get; private set; }

        /// <summary>Gets whether the owner dispatcher advanced during the outer write.</summary>
        internal bool PumpedWhileBlocked { get; private set; }

        /// <summary>Gets whether the outer chooser was hidden during the write.</summary>
        internal bool ChooserHidden { get; private set; }

        /// <summary>Gets whether the write started off the owner thread.</summary>
        internal bool OffOwnerThread { get; private set; }

        /// <summary>Gets whether the reentrant selection committed.</summary>
        internal bool NestedCommitted { get; private set; }

        /// <summary>Gets the directory written for the reentrant selection.</summary>
        internal string? NestedWrite { get; private set; }

        /// <summary>Gets whether the outer write was pending when its chooser returned.</summary>
        internal bool PendingAtReturn { get; private set; }

        /// <summary>Gets the directory written for the outer selection.</summary>
        internal string? WrittenPath { get; private set; }

        /// <summary>Gets whether the nested file chooser pumped while its write was queued.</summary>
        internal bool NestedPumpedWhileBlocked { get; private set; }

        /// <summary>Gets whether the reentrant write started after the outer one finished.</summary>
        internal bool NestedWriteAfterOuter { get; private set; }

        /// <summary>Runs the outer chooser and releases its writer on every exit.</summary>
        /// <returns>This scenario with its observations captured.</returns>
        internal FolderHistoryScenario Run()
        {
            var model = new OpenFolderDialog { InitialDirectory = root, ClientGuid = _client, AddToRecent = false };
            using var backend = CreateFolderHistoryBackend(model, WriteOuter, _owner);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
            timer.Tick += ObserveBlockedWrite;
            bool writerStopped;
            timer.Start();
            try
            {
                Committed = DriveFolderHistoryCommit(backend, selected, window => _chooser = window, HasStarted);
                var writeStarted = HasStarted();
                PendingAtReturn = writeStarted && !HasFinished();
                OffOwnerThread = writeStarted && !ReferenceEquals(_writerThread, _ownerThread);
            }
            finally
            {
                timer.Stop();
                ReleaseWriter();
                writerStopped = !HasStarted() || SpinWait.SpinUntil(HasFinished, WriterTimeout);
            }

            if (!writerStopped)
            {
                throw new TimeoutException("The accepted history writer did not exit after release.");
            }

            return this;
        }

        /// <summary>Observes dispatcher progress before closing the owner or opening a nested chooser.</summary>
        /// <param name="sender">The dispatcher timer.</param>
        /// <param name="args">The timer event arguments.</param>
        private void ObserveBlockedWrite(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            if (PumpedWhileBlocked || !HasStarted() || HasFinished())
            {
                return;
            }

            PumpedWhileBlocked = true;
            ChooserHidden = _chooser != 0 && NativeMethods.Visible(_chooser) == 0;
            if (_owner is not null)
            {
                _owner.Close();
                return;
            }

            try
            {
                RunNested();
            }
            finally
            {
                ReleaseWriter();
            }
        }

        /// <summary>Drives a reentrant chooser while the original writer is held.</summary>
        private void RunNested()
        {
            if (sharedFile is not null)
            {
                (NestedCommitted, NestedPumpedWhileBlocked) = DriveSharedFileHistoryCommit(_client, sharedFile, WriteNested, HasFinished, ReleaseWriter);
                return;
            }

            var model = new OpenFolderDialog { InitialDirectory = root, ClientGuid = Guid.NewGuid(), AddToRecent = false };
            using var backend = CreateFolderHistoryBackend(model, WriteNested, owner: null);
            NestedCommitted = DriveFolderHistoryCommit(backend, nested);
        }

        /// <summary>Captures the outer write and blocks until the dispatcher releases it.</summary>
        /// <param name="client">The dialog client.</param>
        /// <param name="path">The selected directory.</param>
        private void WriteOuter(Guid client, string path)
        {
            _ = client;
            _writerThread = Thread.CurrentThread;
            WrittenPath = path;
            Volatile.Write(ref _started, 1);
            try
            {
                if (!SpinWait.SpinUntil(() => Volatile.Read(ref _released) != 0, WriterTimeout))
                {
                    throw new TimeoutException("The native dialog did not pump while the accepted history write was blocked.");
                }
            }
            finally
            {
                Volatile.Write(ref _finished, 1);
            }
        }

        /// <summary>Captures the nested write and whether the outer write had finished.</summary>
        /// <param name="client">The dialog client.</param>
        /// <param name="path">The selected directory.</param>
        private void WriteNested(Guid client, string path)
        {
            _ = client;
            NestedWriteAfterOuter = HasFinished();
            NestedWrite = path;
        }

        /// <summary>Reads whether the writer has entered.</summary>
        /// <returns>Whether the writer has entered.</returns>
        private bool HasStarted() => Volatile.Read(ref _started) != 0;

        /// <summary>Reads whether the writer has finished.</summary>
        /// <returns>Whether the writer has finished.</returns>
        private bool HasFinished() => Volatile.Read(ref _finished) != 0;

        /// <summary>Signals the outer writer to finish.</summary>
        private void ReleaseWriter() => Volatile.Write(ref _released, 1);
    }
}

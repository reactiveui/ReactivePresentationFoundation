// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks cancellation delivered by the completion callback's nested native iteration.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyNestedIterationCancellation(string root)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "nested-iteration-cancel")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, QueuedChildName)).FullName;
        var previous = Directory.CreateDirectory(Path.Combine(folder, "previous")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = previous, AddToRecent = false };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        using (var driver = new NestedIterationDriver(folder, child, static window => NativeMethods.Respond(window, Cancel)))
        {
            driver.Start();
            var result = Drive(() => dialog.ShowDialog(), driver.Tick);
            driver.Release();
            await Assert.That(driver.ReadyBeforePump).IsTrue();
            await Assert.That(driver.FirstDispatched).IsTrue();
            await Assert.That(driver.InsideCompletion).IsTrue();
            await Assert.That(result).IsFalse();
            await Assert.That(events).IsEqualTo(0);
            await Assert.That(dialog.FolderName).IsEqualTo(previous);
            await Assert.That(driver.WaitForWorkers()).IsTrue();
            await Assert.That(driver.TimedOut).IsFalse();
        }

        await VerifyNestedIterationFailure(root);
    }

    /// <summary>Checks a captured chooser failure dispatched during completion's nested iteration.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyNestedIterationFailure(string root)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "nested-iteration-failure")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, QueuedChildName)).FullName;
        var previous = Directory.CreateDirectory(Path.Combine(folder, "previous")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = previous, AddToRecent = false };
        var expected = new IOException("nested chooser callback failure");
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        var observation = RunOnGtkWorker(() => ExerciseNestedIterationFailure(folder, child, dialog, expected));
        await Assert.That(observation.ReadyBeforePump).IsTrue();
        await Assert.That(observation.FirstDispatched).IsTrue();
        await Assert.That(observation.InsideCompletion).IsTrue();
        await Assert.That(ReferenceEquals(observation.Failure, expected)).IsTrue();
        await Assert.That(events).IsEqualTo(0);
        await Assert.That(dialog.FolderName).IsEqualTo(previous);
        await Assert.That(dialog.FolderNames).IsEquivalentTo(new[] { previous });
        await Assert.That(observation.Retry).IsFalse();
        await Assert.That(observation.WorkersFinished).IsTrue();
        await Assert.That(observation.TimedOut).IsFalse();
    }

    /// <summary>Exercises a direct backend on its GTK owner thread.</summary>
    /// <param name="folder">The chooser folder.</param>
    /// <param name="child">The child entry.</param>
    /// <param name="dialog">The dialog model.</param>
    /// <param name="expected">The injected failure.</param>
    /// <returns>The native observations.</returns>
    private static (bool ReadyBeforePump, bool FirstDispatched, bool InsideCompletion, Exception? Failure,
        bool? Retry, bool WorkersFinished, bool TimedOut) ExerciseNestedIterationFailure(string folder, string child, OpenFolderDialog dialog, IOException expected)
    {
        Exception? failure = null;
        var backend = CreateBackend(dialog);
        var entry = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var captured = entry.GetType().GetField("_failure", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var driver = new NestedIterationDriver(folder, child, _ => captured.SetValue(entry, ExceptionDispatchInfo.Capture(expected)));
        var workersFinished = false;
        var timedOut = false;
        try
        {
            driver.Start();
            var shown = Drive(() => (bool)InvokeBackend(backend, "Show")!, driver.Tick);
            if (shown)
            {
                var names = (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                _ = typeof(OpenFolderDialog).GetMethod("TryAccept", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [names]);
            }
        }
        catch (IOException exception)
        {
            failure = exception;
        }
        finally
        {
            driver.Release();
            workersFinished = driver.WaitForWorkers();
            timedOut = driver.TimedOut;
            driver.Dispose();
            backend.Dispose();
        }

        var retry = Drive(
            () => new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false }.ShowDialog(),
            static (window, _, _) => NativeMethods.Respond(window, Cancel));
        return (driver.ReadyBeforePump, driver.FirstDispatched, driver.InsideCompletion, failure, retry, workersFinished, timedOut);
    }

    /// <summary>Identifies the actual completion callback on the managed stack.</summary>
    /// <returns>Whether the cancellation was dispatched from that callback.</returns>
    private static bool HasCompletionSourceOnStack()
    {
        foreach (var frame in new StackTrace().GetFrames())
        {
            for (var type = frame.GetMethod()?.DeclaringType; type is not null; type = type.DeclaringType)
            {
                if (type.Name == "CompletionSource" && type.DeclaringType?.FullName == "Microsoft.Win32.GtkDialogLoop")
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Queues a native callback specifically in the completion source's nested iteration.</summary>
    private sealed class NestedIterationDriver : IDisposable
    {
        /// <summary>The chooser folder.</summary>
        private readonly string _folder;

        /// <summary>The selected child.</summary>
        private readonly string _child;

        /// <summary>The action dispatched during completion.</summary>
        private readonly Action<nint> _nestedAction;

        /// <summary>Controls validation worker publication.</summary>
        private readonly PendingAcceptanceGate _gate = new();

        /// <summary>The rooted first native callback.</summary>
        private readonly QueuedCancelCallback _first;

        /// <summary>The rooted nested native callback.</summary>
        private readonly QueuedCancelCallback _second;

        /// <summary>Whether acceptance was submitted.</summary>
        private bool _clicked;

        /// <summary>The first pending source, if any.</summary>
        private uint _firstSource;

        /// <summary>The nested pending source, if any.</summary>
        private uint _secondSource;

        /// <summary>Initializes a new instance of the <see cref="NestedIterationDriver"/> class.</summary>
        /// <param name="folder">The chooser folder.</param>
        /// <param name="child">The requested child.</param>
        /// <param name="nestedAction">The action to dispatch in the nested iteration.</param>
        public NestedIterationDriver(string folder, string child, Action<nint> nestedAction)
        {
            _folder = folder;
            _child = child;
            _nestedAction = nestedAction;
            _first = First;
            _second = Second;
        }

        /// <summary>Gets whether acceptance was published before pumping.</summary>
        public bool ReadyBeforePump { get; private set; }

        /// <summary>Gets whether the first source was dispatched.</summary>
        public bool FirstDispatched { get; private set; }

        /// <summary>Gets whether the second source ran inside completion.</summary>
        public bool InsideCompletion { get; private set; }

        /// <summary>Gets whether a worker timed out.</summary>
        public bool TimedOut => _gate.TimedOut;

        /// <summary>Occupies the acceptance workers.</summary>
        public void Start() => _gate.Start();

        /// <summary>Releases the acceptance workers.</summary>
        public void Release() => _gate.Release();

        /// <summary>Waits for the acceptance workers.</summary>
        /// <returns>Whether the workers finished.</returns>
        public bool WaitForWorkers() => _gate.WaitForWorkers();

        /// <summary>Submits acceptance and schedules the first native callback.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether a validation message is displayed.</param>
        /// <param name="tick">The automation tick.</param>
        public void Tick(nint window, bool message, int tick)
        {
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (!_clicked)
            {
                _clicked = SubmitQueuedAcceptance(window, tick, _folder, _child);
                return;
            }

            if (ReadyBeforePump || _gate.PendingTicket is not { } ticket)
            {
                return;
            }

            // A runs in the outer dispatch and queues B for the nested iteration.
            _firstSource = NativeMethods.AddQueuedCancel(DefaultSourcePriority, Marshal.GetFunctionPointerForDelegate(_first), window, 0);
            ReadyBeforePump = PublishQueuedAcceptance(ticket, _gate);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _gate.Release();
            if (_firstSource != 0)
            {
                _ = NativeMethods.RemoveQueuedCancel(_firstSource);
            }

            if (_secondSource != 0)
            {
                _ = NativeMethods.RemoveQueuedCancel(_secondSource);
            }

            GC.KeepAlive(_first);
            GC.KeepAlive(_second);
            _gate.Dispose();
        }

        /// <summary>Queues the second callback.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Zero to remove this source.</returns>
        private int First(nint window)
        {
            _firstSource = 0;
            FirstDispatched = true;
            _secondSource = NativeMethods.AddQueuedCancel(DefaultSourcePriority, Marshal.GetFunctionPointerForDelegate(_second), window, 0);
            return 0;
        }

        /// <summary>Runs the requested nested action.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Zero to remove this source.</returns>
        private int Second(nint window)
        {
            _secondSource = 0;
            InsideCompletion = HasCompletionSourceOnStack();
            _nestedAction(window);
            return 0;
        }
    }
}

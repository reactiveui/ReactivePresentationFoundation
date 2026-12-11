// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The first shortcut name in the native fixture.</summary>
    private const string FirstPlaceName = "first";

    /// <summary>The temporary XDG configuration directory variable.</summary>
    private const string ConfigHomeVariable = "XDG_CONFIG_HOME";

    /// <summary>Checks background custom-place preparation and native shortcut installation.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedCustomPlaces()
    {
        var root = Directory.CreateTempSubdirectory("rpf-custom-places-");
        var previousDirectory = Environment.CurrentDirectory;
        var previousConfig = Environment.GetEnvironmentVariable(ConfigHomeVariable);
        try
        {
            Environment.CurrentDirectory = root.FullName;
            var knownFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "known-folder")).FullName;
            Environment.SetEnvironmentVariable(ConfigHomeVariable, knownFolder);
            var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
            var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
            var first = Directory.CreateDirectory(Path.Combine(physical, FirstPlaceName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, FirstPlaceName));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "alias"), deep);
            var firstInput = Path.Combine(root.FullName, "alias", "..", FirstPlaceName);
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var whitespace = Directory.CreateDirectory(Path.Combine(root.FullName, " ")).FullName;
            var shown = RunOnGtkWorker(() => ExerciseCustomPlaces(root.FullName, firstInput, second, cancelWhileBlocked: false));
            var cancelled = RunOnGtkWorker(() => ExerciseCustomPlaces(root.FullName, firstInput, second, cancelWhileBlocked: true));
            await Assert.That(shown.Accepted).IsFalse();
            await Assert.That(shown.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(shown.WorkerThread).IsTrue();
            await Assert.That(shown.TimedOut).IsFalse();
            await Assert.That(shown.VisibleWhileBlocked).IsTrue();
            await Assert.That(shown.ContentDisabledWhileBlocked).IsTrue();
            await Assert.That(shown.AcceptDisabledWhileBlocked).IsTrue();
            await Assert.That(shown.CancelEnabledWhileBlocked).IsTrue();
            await Assert.That(shown.WorkerFinishedAfterRelease).IsTrue();
            await Assert.That(shown.Places).IsEquivalentTo([first, second, whitespace], TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(cancelled.Accepted).IsFalse();
            await Assert.That(cancelled.Ticks >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(cancelled.WorkerThread).IsTrue();
            await Assert.That(cancelled.TimedOut).IsFalse();
            await Assert.That(cancelled.VisibleWhileBlocked).IsTrue();
            await Assert.That(cancelled.ContentDisabledWhileBlocked).IsTrue();
            await Assert.That(cancelled.AcceptDisabledWhileBlocked).IsTrue();
            await Assert.That(cancelled.CancelEnabledWhileBlocked).IsTrue();
            await Assert.That(cancelled.CancelClicked).IsTrue();
            await Assert.That(cancelled.ReturnedWhileBlocked).IsTrue();
            await Assert.That(cancelled.HasAcceptedFolders).IsFalse();
            await Assert.That(cancelled.WorkerFinishedAfterRelease).IsTrue();
            await Assert.That(cancelled.Places).IsEmpty();
            await VerifyFileDialogPlaceTraversal(root.FullName, firstInput, first);
            await VerifyKnownFolderPlace(root.FullName, second, knownFolder);
            await VerifyMixedPlaceSidebar(root.FullName, knownFolder);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ConfigHomeVariable, previousConfig);
            Environment.CurrentDirectory = previousDirectory;
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks a real known-folder descriptor reaches GTK alongside a literal place.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="literal">An existing literal shortcut.</param>
    /// <param name="knownFolder">The temporary application-data folder.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyKnownFolderPlace(string root, string literal, string knownFolder)
    {
        await Assert.That(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify)).IsEqualTo(knownFolder);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        dialog.CustomPlaces.Add(new(literal));
        dialog.CustomPlaces.Add(FileDialogCustomPlaces.RoamingApplicationData);
        string[] observed = [];
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            var entry = FindFolderNameEntry(window);
            if (message || tick < SelectionTick || CurrentFolder(window) != root || entry == 0 || NativeMethods.CustomPlaceSensitive(entry) == 0)
            {
                return;
            }

            List<string> paths = [];
            foreach (var path in ReadShortcutFolders(window))
            {
                if (path == literal || path == knownFolder)
                {
                    paths.Add(path);
                }
            }

            observed = [.. paths];
            NativeMethods.Respond(window, Cancel);
        });

        await Assert.That(result).IsFalse();
        await Assert.That(observed).IsEquivalentTo([literal, knownFolder], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Holds custom-place resolution while the dispatcher continues.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="first">The first existing shortcut.</param>
    /// <param name="second">The second existing shortcut.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before resolution completes.</param>
    /// <returns>The native observations.</returns>
    private static (bool Accepted, int Ticks, bool WorkerThread, bool TimedOut, bool VisibleWhileBlocked,
        bool ContentDisabledWhileBlocked, bool AcceptDisabledWhileBlocked, bool CancelEnabledWhileBlocked,
        bool CancelClicked, bool ReturnedWhileBlocked, bool HasAcceptedFolders, bool WorkerFinishedAfterRelease,
        string[] Places) ExerciseCustomPlaces(
        string root,
        string first,
        string second,
        bool cancelWhileBlocked)
    {
        var gate = new CustomPlaceGate(first, Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        model.CustomPlaces.Add(new(first));
        model.CustomPlaces.Add(new(Path.Combine(root, "missing")));
        model.CustomPlaces.Add(new(second));
        model.CustomPlaces.Add(new(Path.Combine(root, " ")));
        Func<Guid, string?, string?> resolver = gate.Resolve;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, resolver, null], null)!;
        var state = new CustomPlaceObservation(root, gate, cancelWhileBlocked);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.Tick;
        timer.Start();
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            var returnedWhileBlocked = !gate.Released && !gate.Finished;
            var hasAcceptedFolders = Backend.GetField("_acceptedFolders", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend) is not null;
            gate.Release();
            var workerFinished = gate.WaitForFinish();
            return (accepted, state.Ticks, gate.WorkerThread, gate.TimedOut, state.VisibleWhileBlocked,
                state.ContentDisabledWhileBlocked, state.AcceptDisabledWhileBlocked, state.CancelEnabledWhileBlocked,
                state.CancelClicked, returnedWhileBlocked, hasAcceptedFolders, workerFinished, state.Places);
        }
        finally
        {
            timer.Stop();
            backend.Dispose();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Reads and frees GTK's list of shortcut folders.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <returns>The shortcut paths in GTK order.</returns>
    private static string[] ReadShortcutFolders(nint chooser)
    {
        var list = NativeMethods.ShortcutFolders(chooser);
        List<string> paths = [];
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                paths.Add(Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(node))!);
            }
        }
        finally
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                _ = Call("Free", Marshal.ReadIntPtr(node));
            }

            NativeMethods.FreeList(list);
        }

        return [.. paths];
    }

    /// <summary>Native functions used to inspect custom places.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Lists shortcuts from the embedded chooser.</summary>
        /// <param name="chooser">The chooser or its window.</param>
        /// <returns>The owned shortcut list.</returns>
        internal static nint ShortcutFolders(nint chooser) => ShortcutFoldersCore(FileChooser(chooser));

        /// <summary>Gets effective widget sensitivity, including its ancestors.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>Nonzero when the widget is sensitive.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_is_sensitive")]
        internal static partial int CustomPlaceSensitive(nint widget);
    }

    /// <summary>Tracks a chooser while custom places are prepared.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="gate">The controlled resolver.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before preparation finishes.</param>
    private sealed class CustomPlaceObservation(string root, CustomPlaceGate gate, bool cancelWhileBlocked)
    {
        /// <summary>Gets the number of responsive dispatcher ticks.</summary>
        internal int Ticks { get; private set; }

        /// <summary>Gets whether a chooser was visible while preparation was held.</summary>
        internal bool VisibleWhileBlocked { get; private set; }

        /// <summary>Gets whether chooser content stayed disabled while preparation was held.</summary>
        internal bool ContentDisabledWhileBlocked { get; private set; } = true;

        /// <summary>Gets whether Select stayed disabled while preparation was held.</summary>
        internal bool AcceptDisabledWhileBlocked { get; private set; } = true;

        /// <summary>Gets whether Cancel stayed sensitive while preparation was held.</summary>
        internal bool CancelEnabledWhileBlocked { get; private set; } = true;

        /// <summary>Gets whether the actual GTK Cancel button was clicked.</summary>
        internal bool CancelClicked { get; private set; }

        /// <summary>Gets the shortcut paths returned by GTK.</summary>
        internal string[] Places { get; private set; } = [];

        /// <summary>Releases or cancels a blocked pre-presentation operation.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void Tick(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            if (!gate.Started || gate.Released)
            {
                return;
            }

            var windows = NativeMethods.Windows();
            try
            {
                var window = FindWindow(windows, message: false);
                if (window == 0)
                {
                    return;
                }

                ObserveBlockedChooser(window);
            }
            finally
            {
                NativeMethods.FreeWindows(windows);
            }
        }

        /// <summary>Reads actual GTK shortcuts and cancels the chooser.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The dispatcher tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (!gate.Released || cancelWhileBlocked || message || tick < SelectionTick || CurrentFolder(window) != root)
            {
                return;
            }

            var content = FindFolderNameEntry(window);
            if (content == 0 || NativeMethods.CustomPlaceSensitive(content) == 0)
            {
                return;
            }

            // GTK can include unrelated application shortcuts in its returned list.
            List<string> fixturePlaces = [];
            foreach (var path in ReadShortcutFolders(window))
            {
                if (path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                {
                    fixturePlaces.Add(path);
                }
            }

            Places = [.. fixturePlaces];
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Records widget sensitivity and acts after enough responsive ticks.</summary>
        /// <param name="window">The visible chooser.</param>
        private void ObserveBlockedChooser(nint window)
        {
            VisibleWhileBlocked = true;
            var content = FindFolderNameEntry(window);
            var accept = NativeMethods.ResponseWidget(window, 1);
            var cancel = NativeMethods.ResponseWidget(window, Cancel);
            ContentDisabledWhileBlocked &= content != 0 && NativeMethods.CustomPlaceSensitive(content) == 0;
            AcceptDisabledWhileBlocked &= accept != 0 && NativeMethods.CustomPlaceSensitive(accept) == 0;
            var enabled = cancel != 0 && NativeMethods.CustomPlaceSensitive(cancel) != 0;
            CancelEnabledWhileBlocked &= enabled;
            Ticks++;
            if (Ticks < BlockedResponsiveTicks)
            {
                return;
            }

            if (cancelWhileBlocked)
            {
                if (enabled && !CancelClicked)
                {
                    CancelClicked = true;
                    NativeMethods.ClickButton(cancel);
                }
            }
            else
            {
                gate.Release();
            }
        }
    }

    /// <summary>Holds the first custom-place resolution on its worker.</summary>
    /// <param name="first">The first shortcut path.</param>
    /// <param name="ownerThread">The GTK owner thread.</param>
    private sealed class CustomPlaceGate(string first, int ownerThread)
    {
        /// <summary>Whether the worker entered.</summary>
        private int _started;

        /// <summary>Whether the worker may return.</summary>
        private int _released;

        /// <summary>Whether the gated call finished.</summary>
        private int _finished;

        /// <summary>Whether the resolver ran off the owner thread.</summary>
        private int _workerThread;

        /// <summary>Whether the watchdog expired.</summary>
        private int _timedOut;

        /// <summary>Gets whether the worker entered the gate.</summary>
        internal bool Started => Volatile.Read(ref _started) != 0;

        /// <summary>Gets whether the gate was released.</summary>
        internal bool Released => Volatile.Read(ref _released) != 0;

        /// <summary>Gets whether the resolver returned.</summary>
        internal bool Finished => Volatile.Read(ref _finished) != 0;

        /// <summary>Gets whether the resolver ran off the owner thread.</summary>
        internal bool WorkerThread => Volatile.Read(ref _workerThread) != 0;

        /// <summary>Gets whether the watchdog expired.</summary>
        internal bool TimedOut => Volatile.Read(ref _timedOut) != 0;

        /// <summary>Releases the worker.</summary>
        internal void Release() => Volatile.Write(ref _released, 1);

        /// <summary>Waits for an entered worker before removing its fixture.</summary>
        /// <returns>Whether the worker finished before the timeout.</returns>
        internal bool WaitForFinish()
        {
            if (!Started)
            {
                return false;
            }

            return SpinWait.SpinUntil(() => Finished, TimeSpan.FromSeconds(BlockedTimeoutSeconds));
        }

        /// <summary>Returns the descriptor path after holding the first item.</summary>
        /// <param name="knownFolder">The known-folder identifier.</param>
        /// <param name="path">The literal path.</param>
        /// <returns>The resolved path.</returns>
        internal string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            if (!string.Equals(path, first, StringComparison.Ordinal))
            {
                return path;
            }

            Volatile.Write(ref _workerThread, Environment.CurrentManagedThreadId != ownerThread ? 1 : 0);
            Volatile.Write(ref _started, 1);
            if (!SpinWait.SpinUntil(() => Released, TimeSpan.FromSeconds(BlockedTimeoutSeconds)))
            {
                Volatile.Write(ref _timedOut, 1);
            }

            Volatile.Write(ref _finished, 1);
            return path;
        }
    }
}

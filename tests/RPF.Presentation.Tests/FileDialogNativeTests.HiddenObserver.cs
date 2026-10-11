// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Ordered actions in the hidden-preference observer probes.</summary>
    private enum HiddenObserverStage
    {
        /// <summary>Turn hidden visibility off.</summary>
        FirstToggle,
        /// <summary>Turn hidden visibility back on.</summary>
        SecondToggle,
        /// <summary>Emit the duplicate signal or write the first external value.</summary>
        FirstNotification,
        /// <summary>Write the second external value or cancel.</summary>
        SecondNotification,
        /// <summary>Wait for the final external value.</summary>
        WaitForFalse,
        /// <summary>The chooser was cancelled.</summary>
        Cancelled,
    }

    /// <summary>Checks duplicate notifications and notifications on a non-default GLib context.</summary>
    /// <param name="root">The isolated initial directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyHiddenObserverEdges(string root)
    {
        ResetFocusedHiddenPreference();
        var duplicate = RunOnGtkWorker(() => ObserveHiddenObserverEdge(root, separateContext: false));
        var roundTrip = RunOnGtkWorker(() => ObserveHiddenObserverEdge(root, separateContext: true));
        await Assert.That(duplicate.Completed).IsTrue();
        await Assert.That(duplicate.ObserverConnected).IsTrue();
        await Assert.That(duplicate.PreferenceBeforeSignal).IsFalse();
        await Assert.That(duplicate.PreferenceAfterSignal).IsFalse();
        await Assert.That(duplicate.Persisted).IsTrue();
        await Assert.That(roundTrip.Completed).IsTrue();
        await Assert.That(roundTrip.ObserverConnected).IsTrue();
        await Assert.That(roundTrip.WritesSucceeded).IsTrue();
        await Assert.That(roundTrip.Persisted).IsFalse();
    }

    /// <summary>Runs the ordered chooser and settings operations against the isolated memory backend.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="separateContext">Whether to capture a separate thread-default GLib context.</param>
    /// <returns>The operations and final shared preference.</returns>
    private static HiddenObserverProbe ObserveHiddenObserverEdge(string root, bool separateContext)
    {
        var settings = CreateHiddenPreference(false);
        var context = separateContext ? NativeMethods.ContextNew() : 0;
        if (separateContext && context == 0)
        {
            NativeMethods.HiddenSettingsUnref(settings);
            throw new InvalidOperationException("Could not create an isolated GLib context.");
        }

        try
        {
            if (separateContext)
            {
                NativeMethods.PushThreadDefault(context);
            }

            try
            {
                var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = root, ShowHiddenItems = true, AddToRecent = false });
                HiddenObserverProbe probe;
                try
                {
                    var observer = (nint)Backend.GetField("_hiddenPreferenceSettings", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                    var signal = (nuint)Backend.GetField("_hiddenPreferenceSignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
                    probe = new(settings, observer, signal, separateContext);
                    _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, probe.OnTick);
                }
                finally
                {
                    backend.Dispose();
                    backend.Dispose();
                }

                probe.Persisted = NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
                return probe;
            }
            finally
            {
                if (separateContext)
                {
                    NativeMethods.PopThreadDefault(context);
                }
            }
        }
        finally
        {
            if (context != 0)
            {
                NativeMethods.ContextUnref(context);
            }

            NativeMethods.HiddenSettingsUnref(settings);
        }
    }

    /// <summary>GLib imports used only by the hidden preference observer probes.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a separate GLib main context.</summary>
        /// <returns>The owned context.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_main_context_new")]
        internal static partial nint ContextNew();

        /// <summary>Pushes the context as thread-default.</summary>
        /// <param name="context">The context.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_main_context_push_thread_default")]
        internal static partial void PushThreadDefault(nint context);

        /// <summary>Pops the thread-default context.</summary>
        /// <param name="context">The context.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_main_context_pop_thread_default")]
        internal static partial void PopThreadDefault(nint context);

        /// <summary>Releases the context.</summary>
        /// <param name="context">The context.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_main_context_unref")]
        internal static partial void ContextUnref(nint context);

        /// <summary>Emits the settings changed signal with its key argument.</summary>
        /// <param name="settings">The backend's settings object.</param>
        /// <param name="signal">The detailed signal name.</param>
        /// <param name="key">The changed key.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void EmitChanged(nint settings, string signal, string key);
    }

    /// <summary>Maintains the ordered settings and chooser operations for an observer probe.</summary>
    /// <param name="settings">The external settings object.</param>
    /// <param name="observer">The backend settings object.</param>
    /// <param name="signal">The connected signal handler.</param>
    /// <param name="separateContext">Whether the observer uses another context.</param>
    private sealed class HiddenObserverProbe(nint settings, nint observer, nuint signal, bool separateContext)
    {
        /// <summary>Tracks the next action.</summary>
        private HiddenObserverStage _stage;

        /// <summary>Gets whether the probe reached cancellation.</summary>
        public bool Completed => _stage == HiddenObserverStage.Cancelled;

        /// <summary>Gets whether the observer was connected.</summary>
        public bool ObserverConnected { get; } = observer != 0 && signal != 0;

        /// <summary>Gets the setting before the duplicate signal.</summary>
        public bool PreferenceBeforeSignal { get; private set; } = true;

        /// <summary>Gets the setting after the duplicate signal.</summary>
        public bool PreferenceAfterSignal { get; private set; } = true;

        /// <summary>Gets whether both external writes succeeded.</summary>
        public bool WritesSucceeded { get; private set; } = true;

        /// <summary>Gets or sets the setting after disposal.</summary>
        public bool Persisted { get; set; }

        /// <summary>Advances the probe when the chooser is ready.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The current tick.</param>
        public void OnTick(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (TryToggle(window))
            {
                return;
            }

            if (_stage == HiddenObserverStage.FirstNotification && NativeMethods.HiddenChooserGet(window) != 0)
            {
                NotifyFirst();
            }
            else if (_stage == HiddenObserverStage.SecondNotification)
            {
                NotifySecond(window);
            }
            else if (_stage == HiddenObserverStage.WaitForFalse && NativeMethods.HiddenSettingsGet(settings, HiddenSetting) == 0)
            {
                _stage = HiddenObserverStage.Cancelled;
                CancelChooser(window);
            }
        }

        /// <summary>Responds to the chooser with cancellation.</summary>
        /// <param name="window">The chooser window.</param>
        private static void CancelChooser(nint window)
        {
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Performs the first pair of visibility toggles.</summary>
        /// <param name="window">The chooser window.</param>
        /// <returns>Whether a toggle was performed.</returns>
        private bool TryToggle(nint window)
        {
            if (_stage == HiddenObserverStage.FirstToggle && NativeMethods.HiddenChooserGet(window) != 0)
            {
                ToggleHiddenAction(window);
                _stage = HiddenObserverStage.SecondToggle;
                return true;
            }

            if (_stage != HiddenObserverStage.SecondToggle || NativeMethods.HiddenChooserGet(window) != 0)
            {
                return false;
            }

            ToggleHiddenAction(window);
            _stage = HiddenObserverStage.FirstNotification;
            return true;
        }

        /// <summary>Sends the first notification.</summary>
        private void NotifyFirst()
        {
            if (separateContext)
            {
                WritesSucceeded = NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 1) != 0;
            }
            else if (ObserverConnected)
            {
                PreferenceBeforeSignal = NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
                NativeMethods.EmitChanged(observer, "changed::show-hidden", HiddenSetting);
                PreferenceAfterSignal = NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
            }

            _stage = HiddenObserverStage.SecondNotification;
        }

        /// <summary>Sends the second notification or cancels.</summary>
        /// <param name="window">The chooser window.</param>
        private void NotifySecond(nint window)
        {
            if (separateContext)
            {
                WritesSucceeded &= NativeMethods.HiddenSettingsGet(settings, HiddenSetting) != 0;
                WritesSucceeded &= NativeMethods.HiddenSettingsSet(settings, HiddenSetting, 0) != 0;
                _stage = HiddenObserverStage.WaitForFalse;
            }
            else
            {
                _stage = HiddenObserverStage.Cancelled;
                CancelChooser(window);
            }
        }
    }
}

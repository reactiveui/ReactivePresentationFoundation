// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises native cancellation during caller-owned startup enumeration.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Native startup cancellation completes normally while preserving application exceptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeStartupCancelDuringCallerEnumeration()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FOLDER_NATIVE_STARTUP_CANCEL_TESTS") != "1")
        {
            Skip.Test("Run in a fresh process on an isolated GTK display with RPF_FOLDER_NATIVE_STARTUP_CANCEL_TESTS=1.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(data, Path.GetTempPath()) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) ||
            string.Equals(data, state, StringComparison.Ordinal) || !GlibUsesRecentDirectory(data!))
        {
            Skip.Test("Use separate fresh rpf-dialog-test-* data and state directories under the system temporary directory.");
            return;
        }

        foreach (var create in new Func<CommonItemDialog>[]
        {
            static () => new OpenFolderDialog(),
            static () => new OpenFileDialog(),
            static () => new SaveFileDialog(),
        })
        {
            var cancelled = ExerciseNativeStartupCancel(create(), throwAfterCancel: false);
            await Assert.That(cancelled.Result).IsFalse();
            await Assert.That(cancelled.Observed).IsNull();
            await Assert.That(cancelled.Places.CancelSent).IsTrue();
            await Assert.That(cancelled.Places.Disposed).IsTrue();
            await Assert.That(cancelled.Places.CallerCallbacks).IsTrue();

            var failed = ExerciseNativeStartupCancel(create(), throwAfterCancel: true);
            await Assert.That(failed.Places.CancelSent).IsTrue();
            await Assert.That(failed.Places.Disposed).IsTrue();
            await Assert.That(failed.Places.CallerCallbacks).IsTrue();
            await Assert.That(failed.Observed).IsSameReferenceAs(failed.Places.Expected);
        }
    }

    /// <summary>Runs the public dialog while its caller-owned iterator cancels the native chooser.</summary>
    /// <param name="dialog">The public item dialog to show.</param>
    /// <param name="throwAfterCancel">Whether the iterator also throws its own cancellation exception.</param>
    /// <returns>The dialog result, failure and enumeration observations.</returns>
    private static (bool? Result, Exception? Observed, NativeStartupCancelPlaces Places) ExerciseNativeStartupCancel(CommonItemDialog dialog, bool throwAfterCancel)
    {
        var places = new NativeStartupCancelPlaces(Environment.CurrentManagedThreadId, throwAfterCancel);
        dialog.AddToRecent = false;
        dialog.CustomPlaces = places;
        try
        {
            return (dialog.ShowDialog(), null, places);
        }
        catch (Exception exception)
        {
            return (null, exception, places);
        }
    }

    /// <summary>Native signal emission used to close the chooser during construction.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Emits the delete signal handled by the chooser's native lifetime.</summary>
        /// <param name="instance">The chooser window.</param>
        /// <param name="signal">The delete-event signal name.</param>
        /// <param name="nativeEvent">The unused native event.</param>
        /// <param name="handled">Whether the chooser retained ownership for deferred cleanup.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void EmitStartupDelete(nint instance, string signal, nint nativeEvent, out int handled);
    }

    /// <summary>A caller-owned collection that cancels GTK inside its active MoveNext invocation.</summary>
    /// <param name="caller">The thread owning the collection.</param>
    /// <param name="throwAfterCancel">Whether to throw an application cancellation exception.</param>
    private sealed class NativeStartupCancelPlaces(int caller, bool throwAfterCancel) : IList<FileDialogCustomPlace>
    {
        /// <summary>Gets the original application exception.</summary>
        internal OperationCanceledException Expected { get; } = new("Application iterator cancellation.");

        /// <summary>Gets whether the GTK cancellation response was emitted.</summary>
        internal bool CancelSent { get; private set; }

        /// <summary>Gets whether the iterator was disposed.</summary>
        internal bool Disposed { get; private set; }

        /// <summary>Gets whether enumeration and disposal ran on the caller.</summary>
        internal bool CallerCallbacks { get; private set; } = true;

        int ICollection<FileDialogCustomPlace>.Count => 1;

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator() => Enumerate().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();

        /// <summary>Cancels on the GTK worker before the caller bridge invocation returns.</summary>
        /// <returns>A single unused shortcut.</returns>
        private IEnumerable<FileDialogCustomPlace> Enumerate()
        {
            CallerCallbacks &= Environment.CurrentManagedThreadId == caller;
            try
            {
                CancelSent = RunOnGtkWorker(static () =>
                {
                    var windows = NativeMethods.Windows();
                    try
                    {
                        nint window = 0;
                        for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
                        {
                            var candidate = Marshal.ReadIntPtr(node);
                            if (FindHiddenChooser(candidate) != 0)
                            {
                                window = candidate;
                                break;
                            }
                        }

                        if (window == 0)
                        {
                            throw new InvalidOperationException("The startup chooser did not exist during enumeration.");
                        }

                        // The constructor connects delete-event before enumeration, even when
                        // no asynchronous filesystem probe has made the startup chooser visible.
                        NativeMethods.EmitStartupDelete(window, "delete-event", 0, out var handled);
                        return handled != 0;
                    }
                    finally
                    {
                        NativeMethods.FreeWindows(windows);
                    }
                });
                if (throwAfterCancel)
                {
                    throw Expected;
                }

                yield return new FileDialogCustomPlace(Path.GetTempPath());
            }
            finally
            {
                CallerCallbacks &= Environment.CurrentManagedThreadId == caller;
                Disposed = true;
            }
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks caller-owned custom-place iteration through the public shared-worker session.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeFolderPublicCustomPlaceShutdownDuringMove()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var completion = new TaskCompletionSource<(bool? Result, bool Seen, bool Installed, bool CallerThread, string Calls)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var root = Directory.CreateTempSubdirectory("rpf-public-place-shutdown-");
                try
                {
                    var target = Directory.CreateDirectory(Path.Combine(root.FullName, "place")).FullName;
                    var places = new PublicShutdownPlaces(target);
                    places.Add(new(target));
                    var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, CustomPlaces = places, AddToRecent = false };
                    var seen = false;
                    var installed = false;
                    var result = CancelPostfinishedChooser(dialog, () => seen = true, window =>
                    {
                        installed = ReadShortcutFolders(window).Contains(target, StringComparer.Ordinal);
                        return installed;
                    });
                    completion.SetResult((result, seen, installed, places.CallerThread, string.Join("|", places.Events)));
                }
                finally
                {
                    root.Delete(recursive: true);
                }
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.Result).IsFalse();
        await Assert.That(actual.Seen).IsTrue();
        await Assert.That(actual.Installed).IsTrue();
        await Assert.That(actual.CallerThread).IsTrue();
        await Assert.That(actual.Calls).IsEqualTo("enumerate|move|current|end|dispose");
    }

    /// <summary>Starts caller-dispatcher shutdown on the first custom-place iteration.</summary>
    /// <param name="path">An existing shortcut directory.</param>
    private sealed class PublicShutdownPlaces(string path) : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>The thread owning the supplied collection.</summary>
        private readonly Thread _caller = Thread.CurrentThread;

        /// <summary>Gets the ordered collection callbacks.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets whether callbacks stayed on the caller thread.</summary>
        internal bool CallerThread { get; private set; } = true;

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Record("enumerate");
            return new Enumerator(this, path);
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        /// <summary>Records a callback and its thread.</summary>
        /// <param name="name">The callback marker.</param>
        private void Record(string name)
        {
            CallerThread &= ReferenceEquals(Thread.CurrentThread, _caller);
            Events.Add(name);
        }

        /// <summary>Starts dispatcher shutdown while yielding one shortcut.</summary>
        /// <param name="owner">The collection observation state.</param>
        /// <param name="path">The existing shortcut directory.</param>
        private sealed class Enumerator(PublicShutdownPlaces owner, string path) : IEnumerator<FileDialogCustomPlace>
        {
            /// <summary>Whether the shortcut has been yielded.</summary>
            private bool _moved;

            /// <inheritdoc />
            public FileDialogCustomPlace Current
            {
                get
                {
                    owner.Record("current");
                    return new(path);
                }
            }

            object IEnumerator.Current => Current;

            /// <inheritdoc />
            public bool MoveNext()
            {
                if (_moved)
                {
                    owner.Record("end");
                    return false;
                }

                _moved = true;
                owner.Record("move");
                Dispatcher.CurrentDispatcher.InvokeShutdown();
                return true;
            }

            /// <inheritdoc />
            public void Reset() => throw new NotSupportedException();

            /// <inheritdoc />
            public void Dispose() => owner.Record("dispose");
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WpfPublicPlaceShutdown;

/// <summary>Observes genuine WPF custom-place configuration during dispatcher shutdown.</summary>
public sealed class PublicPlaceShutdownTests
{
    /// <summary>Bounds the operator-driven native chooser observation.</summary>
    private const int TimeoutSeconds = 45;

    /// <summary>Bounds the caller-thread join after the dialog returns.</summary>
    private const int JoinSeconds = 5;

    /// <summary>Checks the public native dialog after shutdown starts inside MoveNext.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownDuringMoveNextContinuesPublicDialog()
    {
        const string filter = "/*/*/PublicPlaceShutdownTests/ShutdownDuringMoveNextContinuesPublicDialog";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test("Run only as an explicitly selected, supervised native Shell dialog test.");
            return;
        }

        var completion = new TaskCompletionSource<(bool? Result, string Calls, bool CallerThread)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var root = Directory.CreateTempSubdirectory("rpf-wpf-public-shutdown-");
                try
                {
                    var path = Directory.CreateDirectory(Path.Combine(root.FullName, "place")).FullName;
                    var places = new ShutdownPlaces(path);
                    places.Add(new(path));
                    var dialog = new OpenFolderDialog
                    {
                        Title = "RPF WPF shutdown oracle 20261209",
                        InitialDirectory = root.FullName,
                        CustomPlaces = places,
                        AddToRecent = false,
                    };
                    var result = dialog.ShowDialog();
                    completion.SetResult((result, string.Join("|", places.Events), places.CallerThread));
                }
                finally
                {
                    Directory.Delete(Path.Combine(root.FullName, "place"));
                    root.Delete();
                }
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.SetApartmentState(ApartmentState.STA);
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();
        await Assert.That(actual.Result).IsFalse();
        await Assert.That(actual.CallerThread).IsTrue();
        await Assert.That(actual.Calls).IsEqualTo("enumerate|move|current|end|dispose");
    }

    /// <summary>Records caller-thread enumeration while starting shutdown.</summary>
    /// <param name="path">The existing custom-place folder.</param>
    private sealed class ShutdownPlaces(string path) : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>The thread owning the collection.</summary>
        private readonly Thread _caller = Thread.CurrentThread;

        /// <summary>Gets the ordered callback log.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets whether callbacks ran on the caller thread.</summary>
        internal bool CallerThread { get; private set; } = true;

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Record("enumerate");
            return new Enumerator(this, path);
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        /// <summary>Records a callback and checks its thread.</summary>
        /// <param name="name">The callback marker.</param>
        private void Record(string name)
        {
            CallerThread &= ReferenceEquals(Thread.CurrentThread, _caller);
            Events.Add(name);
        }

        /// <summary>Yields the folder once, starting shutdown on the first move.</summary>
        /// <param name="owner">The collection observation state.</param>
        /// <param name="path">The existing custom-place folder.</param>
        private sealed class Enumerator(ShutdownPlaces owner, string path) : IEnumerator<FileDialogCustomPlace>
        {
            /// <summary>Whether the folder was yielded.</summary>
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

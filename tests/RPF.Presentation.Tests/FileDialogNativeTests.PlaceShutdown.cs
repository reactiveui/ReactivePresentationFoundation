// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The count callback marker.</summary>
    private const string ShutdownCount = "count";

    /// <summary>The enumerator callback marker.</summary>
    private const string ShutdownEnumerator = "enumerator";

    /// <summary>The iteration callback marker.</summary>
    private const string ShutdownMove = "move";

    /// <summary>The current-value callback marker.</summary>
    private const string ShutdownCurrent = "current";

    /// <summary>The enumerator disposal marker.</summary>
    private const string ShutdownDispose = "dispose";

    /// <summary>The dispatcher starting-handler scenario.</summary>
    private const string ShutdownStarting = "starting";

    /// <summary>The collection callback that starts dispatcher shutdown.</summary>
    private enum ShutdownStage
    {
        /// <summary>The collection count.</summary>
        Count,

        /// <summary>The enumerator factory.</summary>
        Enumerator,

        /// <summary>The iteration callback.</summary>
        Move,

        /// <summary>The current-value callback.</summary>
        Current,

        /// <summary>A chooser opened from a dispatcher starting handler.</summary>
        Starting,
    }

    /// <summary>Checks that dispatcher shutdown stops later collection callbacks.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPlaceShutdown()
    {
        var stageName = Environment.GetEnvironmentVariable("RPF_GTK_PLACE_SHUTDOWN_STAGE");
        if (stageName == "wait-starting")
        {
            await VerifyWaitDuringShutdownStarting();
            return;
        }

        if (stageName == "starting-hint")
        {
            await VerifyPendingHintShutdown();
            return;
        }

        var stage = stageName switch
        {
            ShutdownEnumerator => ShutdownStage.Enumerator,
            ShutdownMove => ShutdownStage.Move,
            ShutdownCurrent => ShutdownStage.Current,
            ShutdownStarting => ShutdownStage.Starting,
            _ => ShutdownStage.Count,
        };
        var places = new ShutdownPlaces(stage);
        var model = new OpenFolderDialog { CustomPlaces = places, AddToRecent = false };
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null], null)!;
        bool accepted;
        Exception? observed = null;
        if (stage == ShutdownStage.Starting)
        {
            accepted = false;
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.ShutdownStarted += (_, _) =>
            {
                try
                {
                    accepted = (bool)InvokeBackend(backend, "Show")!;
                }
                catch (Exception exception)
                {
                    observed = exception;
                }
            };
            dispatcher.InvokeShutdown();
        }
        else
        {
            accepted = (bool)InvokeBackend(backend, "Show")!;
        }

        await Assert.That(accepted).IsFalse();
        await Assert.That(observed).IsNull();
        var expected = stage switch
        {
            ShutdownStage.Enumerator => new[] { ShutdownCount, ShutdownEnumerator, ShutdownDispose },
            ShutdownStage.Move or ShutdownStage.Current => [ShutdownCount, ShutdownEnumerator, ShutdownMove, ShutdownCurrent, ShutdownDispose],
            ShutdownStage.Starting => [],
            _ => [ShutdownCount],
        };
        await Assert.That(places.Events.SequenceEqual(expected)).IsTrue()
            .Because($"Observed callbacks: {string.Join(", ", places.Events)}");
    }

    /// <summary>A collection that initiates dispatcher shutdown from a selected callback.</summary>
    /// <param name="stage">The callback that starts shutdown.</param>
    private sealed class ShutdownPlaces(ShutdownStage stage) : IList<FileDialogCustomPlace>, IEnumerator<FileDialogCustomPlace>
    {
        /// <summary>Whether iteration has already begun.</summary>
        private bool _moved;

        /// <summary>Gets the collection callback log.</summary>
        internal List<string> Events { get; } = [];

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                Observe(ShutdownCount, ShutdownStage.Count);
                return 1;
            }
        }

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        FileDialogCustomPlace IEnumerator<FileDialogCustomPlace>.Current
        {
            get
            {
                Observe(ShutdownCurrent, ShutdownStage.Current);
                return new("place");
            }
        }

        object IEnumerator.Current => ((IEnumerator<FileDialogCustomPlace>)this).Current;

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Observe(ShutdownEnumerator, ShutdownStage.Enumerator);
            return this;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        bool IEnumerator.MoveNext()
        {
            if (_moved)
            {
                throw new InvalidOperationException("Iteration continued after dispatcher shutdown.");
            }

            _moved = true;
            Observe(ShutdownMove, ShutdownStage.Move);
            return true;
        }

        void IEnumerator.Reset() => throw new NotSupportedException();

        void IDisposable.Dispose() => Events.Add(ShutdownDispose);

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();

        /// <summary>Records a callback and optionally starts dispatcher shutdown.</summary>
        /// <param name="name">The callback name.</param>
        /// <param name="callback">The callback kind.</param>
        private void Observe(string name, ShutdownStage callback)
        {
            Events.Add(name);
            if (stage != callback)
            {
                return;
            }

            Dispatcher.CurrentDispatcher.InvokeShutdown();
        }
    }
}

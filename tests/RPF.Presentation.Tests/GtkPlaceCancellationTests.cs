// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks GTK caller enumeration without creating a native chooser.</summary>
public sealed class GtkPlaceCancellationTests
{
    /// <summary>A successful MoveNext reads Current even if cancellation occurs in that callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationDuringMoveNextStillReadsCurrent()
    {
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        var framework = typeof(OpenFolderDialog).Assembly;
        var dialogType = framework.GetType("Microsoft.Win32.GtkFileDialog", throwOnError: true)!;
        var lifetimeType = framework.GetType("Microsoft.Win32.GtkDialogOwnerLifetime", throwOnError: true)!;
        using var lifetime = (IDisposable)Activator.CreateInstance(lifetimeType, instance, null, [null], null)!;
        var cancel = lifetimeType.GetMethod("Cancel", instance)!;
        var places = new CancellingPlaces(() => cancel.Invoke(lifetime, null));
        places.Add(new("unused"));
        var dialog = RuntimeHelpers.GetUninitializedObject(dialogType);
        dialogType.GetField("_model", instance)!.SetValue(dialog, new OpenFolderDialog { CustomPlaces = places });
        dialogType.GetField("_ownerLifetime", instance)!.SetValue(dialog, lifetime);
        var nativeHandle = dialogType.GetField("_dialog", instance)!;
        nativeHandle.SetValue(dialog, (nint)1);
        try
        {
            var result = (bool)dialogType.GetMethod("PrepareFolderPlaces", instance)!.Invoke(dialog, null)!;
            await Assert.That(result).IsFalse();
            await Assert.That(places.CurrentReads).IsEqualTo(1);
            await Assert.That(places.Disposed).IsTrue();
        }
        finally
        {
            nativeHandle.SetValue(dialog, (nint)0);
        }
    }

    /// <summary>A caller-owned collection whose enumerator cancels during MoveNext.</summary>
    /// <param name="cancel">The cancellation action.</param>
    private sealed class CancellingPlaces(Action cancel) : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>Gets the number of Current callbacks.</summary>
        internal int CurrentReads { get; private set; }

        /// <summary>Gets whether the enumerator was disposed.</summary>
        internal bool Disposed { get; private set; }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator() => new Enumerator(this, cancel);

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        /// <summary>Starts cancellation during a successful iteration callback.</summary>
        /// <param name="owner">The observation state.</param>
        /// <param name="cancel">The cancellation action.</param>
        private sealed class Enumerator(CancellingPlaces owner, Action cancel) : IEnumerator<FileDialogCustomPlace>
        {
            /// <inheritdoc />
            public FileDialogCustomPlace Current
            {
                get
                {
                    owner.CurrentReads++;
                    return new("unexpected");
                }
            }

            object IEnumerator.Current => Current;

            /// <inheritdoc />
            public bool MoveNext()
            {
                cancel();
                return true;
            }

            /// <inheritdoc />
            public void Reset() => throw new NotSupportedException();

            /// <inheritdoc />
            public void Dispose() => owner.Disposed = true;
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the order of Windows folder setup around Shell resolution.</summary>
public sealed partial class WindowsFolderDialogConfigureTests
{
    /// <summary>The default hint is sampled after the initial Shell item has resolved.</summary>
    /// <param name="before">The default value before resolution.</param>
    /// <param name="after">The default value supplied by a reentrant callback.</param>
    /// <param name="expected">The expected folder calls.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("", "new-default", "folder")]
    [Arguments("old-default", "", "default,folder")]
    public async Task InitialFolderSamplesDefaultAfterResolution(string before, string after, string expected)
    {
        var model = new OpenFolderDialog { InitialDirectory = "initial", DefaultDirectory = before };
        var released = InvokeInitialFolderWithMutation(model, after);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(expected);
        await Assert.That(released).IsEqualTo((nint)FakeFolder);
        await Assert.That(_initialFolder).IsEqualTo((nint)FakeFolder);
    }

    /// <summary>Runs a fake Shell resolution that changes the live model before returning an item.</summary>
    /// <param name="model">The model to mutate.</param>
    /// <param name="after">The new default hint.</param>
    /// <returns>The released fake item.</returns>
    private static unsafe nint InvokeInitialFolderWithMutation(OpenFolderDialog model, string after)
    {
        Calls.Clear();
        _failureSlot = -1;
        _retainDefaultFolder = false;
        _removeOnDefault = null;
        _initialFolder = 0;
        nint released = 0;
        Func<string, nint> resolve = _ =>
        {
            model.DefaultDirectory = after;
            return FakeFolder;
        };
        Action<nint> release = item => released = item;
        Span<nint> slots = stackalloc nint[FolderSlot + 1];
        slots.Clear();
        slots[DefaultFolderSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetDefaultFolder;
        slots[FolderSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetFolder;
        fixed (nint* table = slots)
        {
            var instance = (nint)table;
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            _ = type.GetMethod("SetInitialFolder", BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, [(nint)(&instance), model, resolve, release]);
        }

        return released;
    }
}

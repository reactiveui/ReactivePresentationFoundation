// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF folder dialog event sink's native return values.</summary>
public sealed class WindowsFolderDialogEventContractTests
{
    /// <summary>A failure while retrieving a result returns S_OK without recording a pump failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkResultFailureReturnsSuccess()
    {
        var result = InvokeFailingFileOk();
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.RecordedError).IsNull();
    }

    /// <summary>Folder-changing is unimplemented while informational callbacks succeed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderNotificationsReturnWpfHResults()
    {
        var assembly = typeof(OpenFolderDialog).Assembly;
        var stateType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogCallbackState", throwOnError: true)!;
        var sinkType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogEvents", throwOnError: true)!;
        var interfaceType = assembly.GetType("Microsoft.Win32.IWindowsFolderDialogEvents", throwOnError: true)!;
        var state = Activator.CreateInstance(stateType, nonPublic: true)!;
        var sink = Activator.CreateInstance(sinkType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [new OpenFolderDialog(), (nint)0, state], null)!;
        var changing = (int)interfaceType.GetMethod("OnFolderChanging")!.Invoke(sink, [(nint)0, (nint)0])!;
        var changed = (int)interfaceType.GetMethod("OnFolderChange")!.Invoke(sink, [(nint)0])!;
        var selection = (int)interfaceType.GetMethod("OnSelectionChange")!.Invoke(sink, [(nint)0])!;
        var type = (int)interfaceType.GetMethod("OnTypeChange")!.Invoke(sink, [(nint)0])!;
        await Assert.That(changing).IsEqualTo(unchecked((int)0x80004001));
        await Assert.That(changed).IsEqualTo(0);
        await Assert.That(selection).IsEqualTo(0);
        await Assert.That(type).IsEqualTo(0);
    }

    /// <summary>Invokes the event sink with a synthetic dialog whose result retrieval fails.</summary>
    /// <returns>The event HRESULT and retained callback error.</returns>
    private static unsafe (int HResult, object? RecordedError) InvokeFailingFileOk()
    {
        const int GetResultsSlot = 27;
        Span<nint> slots = stackalloc nint[GetResultsSlot + 1];
        slots.Clear();
        slots[GetResultsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&FailGetResults;
        fixed (nint* table = slots)
        {
            var instance = (nint)table;
            var assembly = typeof(OpenFolderDialog).Assembly;
            var stateType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogCallbackState", throwOnError: true)!;
            var sinkType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogEvents", throwOnError: true)!;
            var interfaceType = assembly.GetType("Microsoft.Win32.IWindowsFolderDialogEvents", throwOnError: true)!;
            var state = Activator.CreateInstance(stateType, nonPublic: true)!;
            var sink = Activator.CreateInstance(sinkType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [new OpenFolderDialog(), (nint)(&instance), state], null)!;
            var result = (int)interfaceType.GetMethod("OnFileOk")!.Invoke(sink, [(nint)0])!;
            return (result, stateType.GetProperty("Error", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(state));
        }
    }

    /// <summary>Returns a failing Shell result without creating a result array.</summary>
    /// <param name="dialog">The synthetic dialog.</param>
    /// <param name="items">The result array pointer.</param>
    /// <returns>A failing HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int FailGetResults(nint dialog, nint* items) => unchecked((int)0x80004005);
}

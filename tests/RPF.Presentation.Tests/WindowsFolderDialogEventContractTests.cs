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
    /// <summary>The synthetic query failure flag.</summary>
    private const int QueryFailsIndex = 1;

    /// <summary>The synthetic window failure flag.</summary>
    private const int WindowFailsIndex = 2;

    /// <summary>The interface query counter.</summary>
    private const int QueriesIndex = 3;

    /// <summary>The window query counter.</summary>
    private const int WindowsIndex = 4;

    /// <summary>The interface release counter.</summary>
    private const int ReleasesIndex = 5;

    /// <summary>The result retrieval counter.</summary>
    private const int ResultsIndex = 6;

    /// <summary>The missing open-dialog interface flag.</summary>
    private const int OpenUnavailableIndex = 7;

    /// <summary>The single-result fallback counter.</summary>
    private const int SingleResultIndex = 8;

    /// <summary>The successful result flag.</summary>
    private const int SuccessIndex = 9;

    /// <summary>The synthetic selected parsing name.</summary>
    private const string SelectedName = "C:\\selected";

    /// <summary>The two queried interfaces.</summary>
    private const int InterfaceCount = 2;

    /// <summary>The releases for both queried interfaces, array and item.</summary>
    private const int OpenResultReleaseCount = 4;

    /// <summary>A failure while retrieving a result returns S_OK without recording a pump failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkResultFailureReturnsSuccess()
    {
        var result = InvokeFailingFileOk();
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.RecordedError).IsNull();
        await Assert.That(result.Queries).IsEqualTo(InterfaceCount);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(result.Releases).IsEqualTo(InterfaceCount);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>A failed interface query returns success without reading the selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkQueryFailureDoesNotReadResults()
    {
        var result = InvokeFailingFileOk(queryFails: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Queries).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(0);
        await Assert.That(result.Releases).IsEqualTo(0);
    }

    /// <summary>WPF ignores a failed GetWindow HRESULT and continues reading results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkGetWindowFailureStillReadsResults()
    {
        var result = InvokeFailingFileOk(windowFails: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(result.Releases).IsEqualTo(InterfaceCount);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>Without IFileOpenDialog, WPF reads the callback's single result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileOkFallsBackToSingleResult()
    {
        var result = InvokeFailingFileOk(openUnavailable: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Queries).IsEqualTo(InterfaceCount);
        await Assert.That(result.Releases).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(0);
        await Assert.That(result.SingleResults).IsEqualTo(1);
    }

    /// <summary>Both result paths publish the callback's selection and release its interfaces.</summary>
    /// <param name="fallback">Whether the open-dialog interface is absent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FileOkPublishesCallbackSelection(bool fallback)
    {
        var result = InvokeFailingFileOk(openUnavailable: fallback, success: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(SelectedName);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Releases).IsEqualTo(fallback ? InterfaceCount : OpenResultReleaseCount);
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
        var sink = Activator.CreateInstance(sinkType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [new OpenFolderDialog(), state], null)!;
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
    /// <param name="queryFails">Whether the interface query fails.</param>
    /// <param name="windowFails">Whether the window query fails.</param>
    /// <param name="openUnavailable">Whether the open-dialog interface is unavailable.</param>
    /// <param name="success">Whether result retrieval succeeds.</param>
    /// <returns>The event HRESULT and retained callback error.</returns>
    private static unsafe (int HResult, object? RecordedError, int Queries, int Windows, int Releases, int Results, int SingleResults, string FolderName, int Notifications)
        InvokeFailingFileOk(bool queryFails = false, bool windowFails = false, bool openUnavailable = false, bool success = false)
    {
        const int GetResultsSlot = 27;
        Span<nint> slots = stackalloc nint[GetResultsSlot + 1];
        slots.Clear();
        slots[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&QueryWindow;
        slots[2] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&ReleaseWindow;
        slots[3] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindow;
        slots[5] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetParsingName;
        slots[7] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetCount;
        slots[8] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetItem;
        slots[20] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&FailGetResult;
        slots[GetResultsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&FailGetResults;
        fixed (nint* table = slots)
        {
            Span<nint> instance = stackalloc nint[SuccessIndex + 1];
            instance.Clear();
            instance[0] = (nint)table;
            instance[QueryFailsIndex] = queryFails ? 1 : 0;
            instance[WindowFailsIndex] = windowFails ? 1 : 0;
            instance[OpenUnavailableIndex] = openUnavailable ? 1 : 0;
            instance[SuccessIndex] = success ? 1 : 0;
            fixed (nint* instancePointer = instance)
            {
                var assembly = typeof(OpenFolderDialog).Assembly;
                var stateType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogCallbackState", throwOnError: true)!;
                var sinkType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogEvents", throwOnError: true)!;
                var interfaceType = assembly.GetType("Microsoft.Win32.IWindowsFolderDialogEvents", throwOnError: true)!;
                var state = Activator.CreateInstance(stateType, nonPublic: true)!;
                var model = new OpenFolderDialog();
                var notifications = 0;
                model.FolderOk += (_, _) => notifications++;
                var sink = Activator.CreateInstance(
                    sinkType,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    [model, state],
                    null)!;
                var result = (int)interfaceType.GetMethod("OnFileOk")!.Invoke(sink, [(nint)instancePointer])!;
                return (result, stateType.GetProperty("Error", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(state),
                    (int)instance[QueriesIndex], (int)instance[WindowsIndex], (int)instance[ReleasesIndex], (int)instance[ResultsIndex],
                    (int)instance[SingleResultIndex], model.FolderName, notifications);
            }
        }
    }

    /// <summary>Returns the synthetic IOleWindow interface.</summary>
    /// <param name="dialog">The synthetic dialog.</param>
    /// <param name="id">The requested interface identifier.</param>
    /// <param name="result">The returned interface.</param>
    /// <returns>The query HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int QueryWindow(nint dialog, Guid* id, nint* result)
    {
        var instance = (nint*)dialog;
        instance[QueriesIndex]++;
        var isWindow = *id == new Guid("00000114-0000-0000-c000-000000000046");
        var isOpen = *id == new Guid("d57c7288-d4ad-4768-be02-9d969532d960");
        if ((isWindow && instance[QueryFailsIndex] != 0) || (isOpen && instance[OpenUnavailableIndex] != 0) || (!isWindow && !isOpen))
        {
            return unchecked((int)0x80004002);
        }

        *result = dialog;
        return 0;
    }

    /// <summary>Records the window query and returns the configured HRESULT.</summary>
    /// <param name="dialog">The synthetic dialog.</param>
    /// <param name="window">The returned window handle.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetWindow(nint dialog, nint* window)
    {
        var instance = (nint*)dialog;
        instance[WindowsIndex]++;
        *window = 0;
        return instance[WindowFailsIndex] != 0 ? unchecked((int)0x80004005) : 0;
    }

    /// <summary>Records release of the queried interface.</summary>
    /// <param name="dialog">The synthetic dialog.</param>
    /// <returns>The remaining synthetic reference count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe uint ReleaseWindow(nint dialog)
    {
        ((nint*)dialog)[ReleasesIndex]++;
        return 1;
    }

    /// <summary>Returns a failing Shell result without creating a result array.</summary>
    /// <param name="dialog">The synthetic dialog.</param>
    /// <param name="items">The result array pointer.</param>
    /// <returns>A failing HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int FailGetResults(nint dialog, nint* items)
    {
        var instance = (nint*)dialog;
        instance[ResultsIndex]++;
        *items = instance[SuccessIndex] != 0 ? dialog : 0;
        return instance[SuccessIndex] != 0 ? 0 : unchecked((int)0x80004005);
    }

    /// <summary>Records the single-result fallback and returns a failure.</summary>
    /// <param name="dialog">The synthetic dialog.</param>
    /// <param name="item">The returned item.</param>
    /// <returns>A failing HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int FailGetResult(nint dialog, nint* item)
    {
        var instance = (nint*)dialog;
        instance[SingleResultIndex]++;
        *item = instance[SuccessIndex] != 0 ? dialog : 0;
        return instance[SuccessIndex] != 0 ? 0 : unchecked((int)0x80004005);
    }

    /// <summary>Returns one item in the synthetic result array.</summary>
    /// <param name="items">The synthetic array.</param>
    /// <param name="count">The item count.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetCount(nint items, uint* count)
    {
        *count = 1;
        return 0;
    }

    /// <summary>Returns the synthetic Shell item.</summary>
    /// <param name="items">The synthetic array.</param>
    /// <param name="index">The selected index.</param>
    /// <param name="item">The returned item.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetItem(nint items, uint index, nint* item)
    {
        *item = items;
        return 0;
    }

    /// <summary>Returns the selected desktop-absolute parsing name.</summary>
    /// <param name="item">The synthetic item.</param>
    /// <param name="format">The requested Shell display-name format.</param>
    /// <param name="name">The allocated result.</param>
    /// <returns>A successful HRESULT for the expected format.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetParsingName(nint item, uint format, nint* name)
    {
        if (format != 0x80028000)
        {
            return unchecked((int)0x80004005);
        }

        *name = Marshal.StringToCoTaskMemUni(SelectedName);
        return 0;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native file-OK callback's selection rollback boundary.</summary>
public sealed partial class WindowsFolderDialogCallbackTransactionTests
{
    /// <summary>The initial selection.</summary>
    private const string InitialName = "C:\\initial";

    /// <summary>The selection installed during the window query.</summary>
    private const string WindowName = "C:\\window";

    /// <summary>The selection installed during result retrieval.</summary>
    private const string ReentrantName = "C:\\reentrant";

    /// <summary>The name returned by the synthetic Shell item.</summary>
    private const string SelectedName = "C:\\selected";

    /// <summary>The field containing the managed model handle.</summary>
    private const int HandleIndex = 1;

    /// <summary>The field controlling result retrieval failure.</summary>
    private const int FailureIndex = 2;

    /// <summary>The field controlling mutation during GetWindow.</summary>
    private const int MutateWindowIndex = 3;

    /// <summary>The result retrieval call count field.</summary>
    private const int ResultsIndex = 4;

    /// <summary>The GetWindow call count field.</summary>
    private const int WindowIndex = 5;

    /// <summary>The flag requesting an S_OK null display-name pointer.</summary>
    private const int NullNameIndex = 6;

    /// <summary>The open-dialog GetResults vtable slot.</summary>
    private const int GetResultsSlot = 27;

    /// <summary>The failing HRESULT returned by the synthetic dialog.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>A failing reentrant results read restores the selection present before the read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReadRestoresPreviousSelection()
    {
        var result = InvokeFileOk(fail: true, cancel: false, mutateWindow: false);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(InitialName);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>A veto restores the selection from before the reentrant result read.</summary>
    /// <param name="mutateWindow">Whether the preceding window query changes the rollback selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VetoRestoresPreviousSelection(bool mutateWindow)
    {
        var result = InvokeFileOk(fail: false, cancel: true, mutateWindow: mutateWindow);
        await Assert.That(result.HResult).IsEqualTo(1);
        await Assert.That(result.FolderName).IsEqualTo(mutateWindow ? WindowName : InitialName);
        await Assert.That(result.ObservedName).IsEqualTo(SelectedName);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>A throwing handler also restores the selection from before result retrieval.</summary>
    /// <param name="mutateWindow">Whether the preceding window query changes the rollback selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingHandlerRestoresPreviousSelection(bool mutateWindow)
    {
        var result = InvokeFileOk(fail: false, cancel: false, mutateWindow: mutateWindow, throwOnEvent: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(mutateWindow ? WindowName : InitialName);
        await Assert.That(result.ObservedName).IsEqualTo(SelectedName);
        await Assert.That(result.Notifications).IsEqualTo(1);
    }

    /// <summary>An accepted result replaces the reentrant selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptedReadPublishesSelection()
    {
        var result = InvokeFileOk(fail: false, cancel: false, mutateWindow: false);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(SelectedName);
        await Assert.That(result.ObservedName).IsEqualTo(SelectedName);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>A window-query mutation occurs before the rollback snapshot and survives a failed read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReadRetainsWindowQueryMutation()
    {
        var result = InvokeFileOk(fail: true, cancel: false, mutateWindow: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(WindowName);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>Preserves a null display name from an S_OK Shell response and applies ordinary acceptance rollback.</summary>
    /// <param name="cancel">Whether the handler vetoes acceptance.</param>
    /// <param name="throwOnEvent">Whether the handler throws after observing the null selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task NullDisplayNamePreservesSelectionShapeAndRollback(bool cancel, bool throwOnEvent)
    {
        var result = InvokeFileOk(fail: false, cancel, mutateWindow: true, throwOnEvent, nullName: true);
        var rollback = cancel || throwOnEvent;
        await Assert.That(result.HResult).IsEqualTo(cancel && !throwOnEvent ? 1 : 0);
        await Assert.That(result.FolderName).IsEqualTo(rollback ? WindowName : null);
        await Assert.That(result.ObservedName).IsNull();
        await Assert.That(result.NullNameObserved).IsTrue();
        await Assert.That(result.NullNameRetained).IsEqualTo(!rollback);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
    }

    /// <summary>Invokes the actual event sink against a synthetic COM dialog.</summary>
    /// <param name="fail">Whether GetResults fails after mutating the model.</param>
    /// <param name="cancel">Whether the FolderOk handler vetoes the selection.</param>
    /// <param name="mutateWindow">Whether GetWindow also mutates the model.</param>
    /// <param name="throwOnEvent">Whether the event handler throws.</param>
    /// <param name="nullName">Whether GetDisplayName succeeds with a null pointer.</param>
    /// <param name="failureStage">The enumeration method to fail, or zero.</param>
    /// <param name="emptyConfiguration">Optional empty-array model and handler configuration.</param>
    /// <returns>The callback result and observed model state.</returns>
    private static unsafe (int HResult, string FolderName, string? ObservedName, int Notifications, int Results, int Windows, bool NullNameObserved, bool NullNameRetained, int FailureCalls)
        InvokeFileOk(
        bool fail,
        bool cancel,
        bool mutateWindow,
        bool throwOnEvent = false,
        bool nullName = false,
        int failureStage = 0,
        Action<OpenFolderDialog>? emptyConfiguration = null)
    {
        Span<nint> table = stackalloc nint[GetResultsSlot + 1];
        table.Clear();
        table[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&Query;
        table[2] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        table[3] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindow;
        table[5] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetName;
        table[7] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetCount;
        table[8] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetItem;
        table[GetResultsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetResults;
        var model = new OpenFolderDialog { FolderName = InitialName };
        emptyConfiguration?.Invoke(model);
        var notifications = 0;
        string? observedName = null;
        var nullNameObserved = false;
        model.FolderOk += (_, args) =>
        {
            notifications++;
            observedName = model.FolderName;
            nullNameObserved = model.FolderName is null && model.FolderNames is [null];
            if (throwOnEvent)
            {
                throw new InvalidOperationException("Simulated FolderOk failure.");
            }

            args.Cancel = cancel;
        };
        var handle = GCHandle.Alloc(model);
        try
        {
            Span<nint> instance = stackalloc nint[EmptyResultsIndex + 1];
            instance.Clear();
            instance[HandleIndex] = GCHandle.ToIntPtr(handle);
            instance[FailureIndex] = fail ? 1 : failureStage;
            instance[MutateWindowIndex] = mutateWindow ? 1 : 0;
            instance[NullNameIndex] = nullName ? 1 : 0;
            instance[EmptyResultsIndex] = emptyConfiguration is not null ? 1 : 0;
            fixed (nint* vtable = table, dialog = instance)
            {
                instance[0] = (nint)vtable;
                var hresult = InvokeSink(model, (nint)dialog);
                return (hresult, model.FolderName, observedName, notifications, (int)instance[ResultsIndex], (int)instance[WindowIndex],
                    nullNameObserved, model.FolderName is null && model.FolderNames is [null], (int)instance[FailureCallsIndex]);
            }
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>Invokes the real managed folder callback with the supplied synthetic Shell pointer.</summary>
    /// <param name="model">The folder dialog model.</param>
    /// <param name="dialog">The synthetic Shell pointer.</param>
    /// <returns>The native callback HRESULT.</returns>
    private static int InvokeSink(OpenFolderDialog model, nint dialog)
    {
        var assembly = typeof(OpenFolderDialog).Assembly;
        var stateType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogCallbackState", throwOnError: true)!;
        var sinkType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogEvents", throwOnError: true)!;
        var interfaceType = assembly.GetType("Microsoft.Win32.IWindowsFolderDialogEvents", throwOnError: true)!;
        var state = Activator.CreateInstance(stateType, nonPublic: true)!;
        var sink = Activator.CreateInstance(sinkType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [model, state], null)!;
        return (int)interfaceType.GetMethod("OnFileOk")!.Invoke(sink, [dialog])!;
    }

    /// <summary>Returns the requested synthetic interfaces.</summary>
    /// <param name="self">The synthetic dialog.</param>
    /// <param name="id">The requested interface identifier.</param>
    /// <param name="result">The returned interface.</param>
    /// <returns>The query HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Query(nint self, Guid* id, nint* result)
    {
        if (*id != new Guid("00000114-0000-0000-c000-000000000046") && *id != new Guid("d57c7288-d4ad-4768-be02-9d969532d960"))
        {
            *result = 0;
            return unchecked((int)0x80004002);
        }

        *result = self;
        return 0;
    }

    /// <summary>Releases a synthetic interface.</summary>
    /// <param name="self">The synthetic interface.</param>
    /// <returns>The synthetic reference count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Release(nint self) => 1;

    /// <summary>Optionally mutates the selection before the results transaction begins.</summary>
    /// <param name="self">The synthetic dialog.</param>
    /// <param name="window">The returned window handle.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetWindow(nint self, nint* window)
    {
        var instance = (nint*)self;
        instance[WindowIndex]++;
        if (instance[MutateWindowIndex] != 0)
        {
            ((OpenFolderDialog)GCHandle.FromIntPtr(instance[HandleIndex]).Target!).FolderName = WindowName;
        }

        *window = 0;
        return instance[FailureIndex] == -1 ? Failure : 0;
    }

    /// <summary>Reenters the model and returns either a result array or an error.</summary>
    /// <param name="self">The synthetic dialog.</param>
    /// <param name="items">The returned result array.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetResults(nint self, nint* items)
    {
        var instance = (nint*)self;
        instance[ResultsIndex]++;
        ((OpenFolderDialog)GCHandle.FromIntPtr(instance[HandleIndex]).Target!).FolderName = ReentrantName;
        *items = instance[FailureIndex] != 1 ? self : 0;
        return instance[FailureIndex] != 1 ? 0 : Failure;
    }

    /// <summary>Returns one selected item.</summary>
    /// <param name="self">The synthetic array.</param>
    /// <param name="count">The item count.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetCount(nint self, uint* count)
    {
        if (FailEnumerationStage(self, CountFailureStage))
        {
            *count = 0;
            return Failure;
        }

        *count = ((nint*)self)[EmptyResultsIndex] != 0 ? 0U : 1U;
        return 0;
    }

    /// <summary>Returns the selected synthetic item.</summary>
    /// <param name="self">The synthetic array.</param>
    /// <param name="index">The selected index.</param>
    /// <param name="item">The returned item.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetItem(nint self, uint index, nint* item)
    {
        if (FailEnumerationStage(self, ItemFailureStage))
        {
            *item = 0;
            return Failure;
        }

        *item = self;
        return 0;
    }

    /// <summary>Returns the selected item's desktop-absolute parsing name.</summary>
    /// <param name="self">The synthetic item.</param>
    /// <param name="format">The requested name format.</param>
    /// <param name="name">The allocated name.</param>
    /// <returns>The result HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetName(nint self, uint format, nint* name)
    {
        if (FailEnumerationStage(self, NameFailureStage))
        {
            *name = 0;
            return Failure;
        }

        if (format != 0x80028000)
        {
            return Failure;
        }

        *name = ((nint*)self)[NullNameIndex] != 0 ? 0 : Marshal.StringToCoTaskMemUni(SelectedName);
        return 0;
    }
}

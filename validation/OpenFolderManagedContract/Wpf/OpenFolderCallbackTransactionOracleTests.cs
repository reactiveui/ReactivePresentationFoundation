// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Checks genuine WPF 11 native file-OK callback rollback against synthetic Shell interfaces.</summary>
/// <remarks>
/// The synthetic interfaces share an identity and use inert reference-count methods. These tests establish
/// callback HRESULTs, selection rollback and call ordering only. They do not validate COM reference-count
/// correctness, Shell identity, registration, chooser presentation or native lifetime behavior.
/// Null-name cases include single-item selections and mixed open-file selections with configured extensions.
/// </remarks>
public sealed partial class OpenFolderCallbackTransactionOracleTests
{
    /// <summary>The save-model selection discriminator.</summary>
    private const int SaveModelKind = 2;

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

    /// <summary>The flag selecting the save-dialog single-result interface.</summary>
    private const int SaveDialogIndex = 7;

    /// <summary>The open-dialog GetResults vtable slot.</summary>
    private const int GetResultsSlot = 27;

    /// <summary>The failing HRESULT returned by the synthetic dialog.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>Exercises the genuine WPF callback through its COM callable wrapper without showing a chooser.</summary>
    /// <param name="fail">Whether result retrieval fails after reentering the model.</param>
    /// <param name="cancel">Whether the handler vetoes acceptance.</param>
    /// <param name="mutateWindow">Whether GetWindow changes the pretransaction selection.</param>
    /// <param name="throwOnEvent">Whether the handler throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false, false)]
    [Arguments(false, false, false, true)]
    [Arguments(false, false, true, false)]
    [Arguments(false, false, true, true)]
    [Arguments(false, true, false, false)]
    [Arguments(false, true, false, true)]
    [Arguments(false, true, true, false)]
    [Arguments(false, true, true, true)]
    [Arguments(true, false, false, false)]
    [Arguments(true, false, false, true)]
    [Arguments(true, false, true, false)]
    [Arguments(true, false, true, true)]
    [Arguments(true, true, false, false)]
    [Arguments(true, true, false, true)]
    [Arguments(true, true, true, false)]
    [Arguments(true, true, true, true)]
    public async Task CallbackRollbackMatchesNativeContract(bool fail, bool cancel, bool mutateWindow, bool throwOnEvent)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the genuine Windows WPF runtime; no interactive desktop is needed.");
            return;
        }

        var result = InvokeFileOk(fail, cancel, mutateWindow, throwOnEvent);
        await CheckResult(result, fail, cancel, mutateWindow, throwOnEvent);
    }

    /// <summary>Preserves a null display name from an S_OK Shell response and applies ordinary acceptance rollback.</summary>
    /// <param name="cancel">Whether the handler vetoes acceptance.</param>
    /// <param name="throwOnEvent">Whether the handler throws after observing the null selection.</param>
    /// <param name="fileDialog">Whether to exercise the genuine open-file model.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, true, false)]
    [Arguments(false, false, true)]
    [Arguments(true, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, true, true)]
    public async Task NullDisplayNamePreservesSelectionShapeAndRollback(bool cancel, bool throwOnEvent, bool fileDialog)
    {
        var result = InvokeFileOk(fail: false, cancel, mutateWindow: true, throwOnEvent, nullName: true, modelKind: fileDialog ? 1 : 0);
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

    /// <summary>Default open-file validation rolls a null Shell name back before FileOk.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullOpenFileNameWithValidationRestoresPreviousSelection()
    {
        var result = InvokeFileOk(false, false, true, nullName: true, modelKind: 1, validateNames: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(WindowName);
        await Assert.That(result.NullNameObserved).IsFalse();
        await Assert.That(result.NullNameRetained).IsFalse();
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>Checks genuine save-dialog null-name processing through the single-result fallback.</summary>
    /// <param name="validateNames">Whether default name validation runs.</param>
    /// <param name="cancel">Whether the handler vetoes acceptance.</param>
    /// <param name="throwOnEvent">Whether the handler throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    public async Task NullSaveFileNameUsesSingleResultFallback(bool validateNames, bool cancel, bool throwOnEvent)
    {
        var result = InvokeFileOk(false, cancel, true, throwOnEvent, nullName: true, modelKind: SaveModelKind, validateNames: validateNames);
        var rollback = cancel || throwOnEvent;
        await Assert.That(result.HResult).IsEqualTo(cancel && !throwOnEvent ? 1 : 0);
        await Assert.That(result.FolderName).IsEqualTo(rollback ? WindowName : null);
        await Assert.That(result.NullNameObserved).IsTrue();
        await Assert.That(result.NullNameRetained).IsEqualTo(!rollback);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
    }

    /// <summary>Checks the native callback observation against the expected transaction.</summary>
    /// <param name="result">The actual WPF callback observation.</param>
    /// <param name="fail">Whether result retrieval failed.</param>
    /// <param name="cancel">Whether acceptance was vetoed.</param>
    /// <param name="mutateWindow">Whether GetWindow changed the model.</param>
    /// <param name="throwOnEvent">Whether the event handler threw.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckResult(
        (int HResult, string FolderName, string? ObservedName, int Notifications, int Results, int Windows, bool NullNameObserved, bool NullNameRetained, int FailureCalls, int FilterReads) result,
        bool fail,
        bool cancel,
        bool mutateWindow,
        bool throwOnEvent)
    {
        var accepted = !fail && !cancel && !throwOnEvent;
        var previousName = mutateWindow ? WindowName : InitialName;
        await Assert.That(result.HResult).IsEqualTo(!fail && cancel && !throwOnEvent ? 1 : 0);
        await Assert.That(result.FolderName).IsEqualTo(accepted ? SelectedName : previousName);
        await Assert.That(result.ObservedName).IsEqualTo(fail ? null : SelectedName);
        await Assert.That(result.Notifications).IsEqualTo(fail ? 0 : 1);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
    }

    /// <summary>Invokes the actual event sink against a synthetic COM dialog.</summary>
    /// <param name="fail">Whether result reading fails.</param>
    /// <param name="cancel">Whether the FolderOk handler vetoes the selection.</param>
    /// <param name="mutateWindow">Whether GetWindow also mutates the model.</param>
    /// <param name="throwOnEvent">Whether the event handler throws.</param>
    /// <param name="nullName">Whether GetDisplayName succeeds with a null pointer.</param>
    /// <param name="modelKind">Zero for folder, one for open-file, two for save-file.</param>
    /// <param name="validateNames">Whether the file model validates the Shell name.</param>
    /// <returns>The callback result and observed model state.</returns>
    private static (int HResult, string FolderName, string? ObservedName, int Notifications, int Results, int Windows, bool NullNameObserved, bool NullNameRetained, int FailureCalls, int FilterReads)
        InvokeFileOk(
        bool fail,
        bool cancel,
        bool mutateWindow,
        bool throwOnEvent = false,
        bool nullName = false,
        int modelKind = 0,
        bool validateNames = false)
        => InvokeConfiguredFileOk(CreateModel(modelKind == 1, validateNames, modelKind == SaveModelKind), fail ? 1 : 0, cancel, mutateWindow, throwOnEvent, nullName);

    /// <summary>Invokes the genuine callback with a configured model and optional mixed names.</summary>
    /// <param name="model">The configured dialog model.</param>
    /// <param name="failureStage">The Shell method to fail, or zero.</param>
    /// <param name="cancel">Whether the event vetoes acceptance.</param>
    /// <param name="mutateWindow">Whether the window query changes the selection.</param>
    /// <param name="throwOnEvent">Whether the event throws.</param>
    /// <param name="nullName">Whether the default item has a null name.</param>
    /// <param name="names">The optional mixed selection.</param>
    /// <returns>The callback observation.</returns>
    private static unsafe (int HResult, string FolderName, string? ObservedName, int Notifications, int Results, int Windows,
        bool NullNameObserved, bool NullNameRetained, int FailureCalls, int FilterReads)
        InvokeConfiguredFileOk(CommonItemDialog model, int failureStage, bool cancel, bool mutateWindow, bool throwOnEvent = false, bool nullName = false, string?[]? names = null)
    {
        var table = CreateTable();
        var notifications = 0;
        string? observedName = null;
        var nullNameObserved = false;
        CancelEventHandler handler = (_, args) =>
        {
            notifications++;
            observedName = Name(model);
            nullNameObserved = Name(model) is null && Names(model) is [null];
            if (throwOnEvent)
            {
                throw new InvalidOperationException("Simulated FolderOk failure.");
            }

            args.Cancel = cancel;
        };
        Subscribe(model, handler);
        var handle = GCHandle.Alloc(model);
        var namesHandle = GCHandle.Alloc(names);
        var itemCount = names?.Length ?? 1;
        try
        {
            Span<nint> instance = stackalloc nint[ItemPointersIndex + 1];
            instance.Clear();
            int* counters = stackalloc int[2] { 0, 0 };
            instance[FailureCallsPointerIndex] = (nint)counters;
            instance[FilterReadsPointerIndex] = (nint)(counters + 1);
            instance[NamesHandleIndex] = GCHandle.ToIntPtr(namesHandle);
            Span<nint> items = new nint[itemCount * (ItemPointersIndex + 1)];
            instance[HandleIndex] = GCHandle.ToIntPtr(handle);
            instance[FailureIndex] = failureStage;
            instance[MutateWindowIndex] = mutateWindow ? 1 : 0;
            instance[NullNameIndex] = nullName ? 1 : 0;
            instance[SaveDialogIndex] = model is SaveFileDialog ? 1 : 0;
            fixed (nint* vtable = table, dialog = instance)
            {
                instance[0] = (nint)vtable;
                fixed (nint* itemPointers = items)
                {
                    instance[ItemPointersIndex] = (nint)itemPointers;
                    for (var index = 0; index < itemCount; index++)
                    {
                        instance.CopyTo(items[(index * (ItemPointersIndex + 1))..]);
                        items[(index * (ItemPointersIndex + 1)) + ItemNumberIndex] = index;
                    }

                    var hresult = InvokeNativeCallback(model, (nint)dialog);
                    return (hresult, Name(model), observedName, notifications, (int)instance[ResultsIndex], (int)instance[WindowIndex],
                        nullNameObserved, Name(model) is null && Names(model) is [null], counters[0], counters[1]);
                }
            }
        }
        finally
        {
            handle.Free();
            namesHandle.Free();
        }
    }

    /// <summary>Creates the synthetic Shell method table.</summary>
    /// <returns>The pinned-by-caller table.</returns>
    private static unsafe nint[] CreateTable()
    {
        var table = new nint[GetResultsSlot + 1];
        table[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&Query;
        table[1] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        table[2] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        table[3] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindow;
        table[5] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetName;
        table[6] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetFilterIndex;
        table[7] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetCount;
        table[8] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetItem;
        table[20] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetResults;
        table[GetResultsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetResults;
        return table;
    }

    /// <summary>Creates the genuine WPF model with its public initial selection.</summary>
    /// <param name="fileDialog">Whether to create an open-file dialog.</param>
    /// <param name="validateNames">Whether to validate file names.</param>
    /// <param name="saveDialog">Whether to create a save dialog.</param>
    /// <returns>The model.</returns>
    private static CommonItemDialog CreateModel(bool fileDialog, bool validateNames, bool saveDialog) => saveDialog
        ? new SaveFileDialog { FileName = InitialName, ValidateNames = validateNames }
        : CreateOpenModel(fileDialog, validateNames);

    /// <summary>Creates an open-file or folder model.</summary>
    /// <param name="fileDialog">Whether to create an open-file dialog.</param>
    /// <param name="validateNames">Whether to validate file names.</param>
    /// <returns>The model.</returns>
    private static CommonItemDialog CreateOpenModel(bool fileDialog, bool validateNames) => fileDialog
        ? new OpenFileDialog { FileName = InitialName, ValidateNames = validateNames }
        : new OpenFolderDialog { FolderName = InitialName };

    /// <summary>Reads the public selection name for either genuine WPF model.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The current selection name.</returns>
    private static string Name(CommonItemDialog model) => model is FileDialog file ? file.FileName : ((OpenFolderDialog)model).FolderName;

    /// <summary>Reads the public selection array for either genuine WPF model.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The current selection array.</returns>
    private static string[] Names(CommonItemDialog model) => model is FileDialog file ? file.FileNames : ((OpenFolderDialog)model).FolderNames;

    /// <summary>Changes the public selection during synthetic Shell reentry.</summary>
    /// <param name="model">The model.</param>
    /// <param name="name">The reentrant selection.</param>
    private static void SetName(CommonItemDialog model, string name)
    {
        if (model is FileDialog file)
        {
            file.FileName = name;
        }
        else
        {
            ((OpenFolderDialog)model).FolderName = name;
        }
    }

    /// <summary>Subscribes to the model's public acceptance event.</summary>
    /// <param name="model">The model.</param>
    /// <param name="handler">The acceptance observer.</param>
    private static void Subscribe(CommonItemDialog model, CancelEventHandler handler)
    {
        if (model is FileDialog file)
        {
            file.FileOk += handler;
        }
        else
        {
            ((OpenFolderDialog)model).FolderOk += handler;
        }
    }

    /// <summary>Calls the real WPF event sink through its COM callable wrapper.</summary>
    /// <param name="model">The genuine WPF dialog model.</param>
    /// <param name="dialog">The synthetic Shell interface pointer.</param>
    /// <returns>The HRESULT seen by native Shell code.</returns>
    private static unsafe int InvokeNativeCallback(CommonItemDialog model, nint dialog)
    {
        var assembly = typeof(OpenFolderDialog).Assembly;
        var sinkType = assembly.GetType("Microsoft.Win32.CommonItemDialog+VistaDialogEvents", true)!;
        var interfaceType = assembly.GetType("MS.Internal.AppModel.IFileDialogEvents", true)!;
        var callbackType = sinkType.GetNestedType("OnOkCallback", BindingFlags.Public | BindingFlags.NonPublic)!;
        var callback = typeof(CommonItemDialog).GetMethod("HandleItemOk", BindingFlags.NonPublic | BindingFlags.Instance)!.CreateDelegate(callbackType, model);

        // Bypass only Advise/Unadvise registration; invoke the genuine callback and transaction below.
        var sink = RuntimeHelpers.GetUninitializedObject(sinkType);
        sinkType.GetField("_okCallback", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(sink, callback);
        var rcw = Marshal.GetObjectForIUnknown(dialog);
        try
        {
            var eventPtr = Marshal.GetComInterfaceForObject(sink, interfaceType);
            try
            {
                return ((delegate* unmanaged[Stdcall]<nint, nint, int>)(*(nint**)eventPtr)[3])(eventPtr, dialog);
            }
            finally
            {
                _ = Marshal.Release(eventPtr);
            }
        }
        finally
        {
            _ = Marshal.FinalReleaseComObject(rcw);
        }
    }

    /// <summary>Returns the requested synthetic interfaces.</summary>
    /// <param name="self">The synthetic dialog.</param>
    /// <param name="id">The requested interface identifier.</param>
    /// <param name="result">The returned interface.</param>
    /// <returns>The query HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Query(nint self, Guid* id, nint* result)
    {
        if (*id == new Guid("d57c7288-d4ad-4768-be02-9d969532d960") && ((nint*)self)[SaveDialogIndex] != 0)
        {
            *result = 0;
            return unchecked((int)0x80004002);
        }

        if (*id != new Guid("00000000-0000-0000-c000-000000000046")
            && *id != new Guid("00000114-0000-0000-c000-000000000046")
            && *id != new Guid("d57c7288-d4ad-4768-be02-9d969532d960")
            && *id != new Guid("42f85136-db7e-439c-85f1-e4075d135fc8")
            && *id != new Guid("b63ea76d-1f85-456f-a19c-48159efa858b")
            && *id != new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"))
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
            SetName((CommonItemDialog)GCHandle.FromIntPtr(instance[HandleIndex]).Target!, WindowName);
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
        SetName((CommonItemDialog)GCHandle.FromIntPtr(instance[HandleIndex]).Target!, ReentrantName);
        if (GCHandle.FromIntPtr(instance[HandleIndex]).Target is FileDialog file)
        {
            file.FilterIndex = ReentrantFilter;
        }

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

        *count = (uint)(((string?[]?)GCHandle.FromIntPtr(((nint*)self)[NamesHandleIndex]).Target)?.Length ?? 1);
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

        *item = ((nint*)self)[ItemPointersIndex] + ((nint)index * (ItemPointersIndex + 1) * sizeof(nint));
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

        var names = (string?[]?)GCHandle.FromIntPtr(((nint*)self)[NamesHandleIndex]).Target;
        var defaultName = ((nint*)self)[NullNameIndex] != 0 ? null : SelectedName;
        var value = names is null ? defaultName : names[(int)((nint*)self)[ItemNumberIndex]];
        *name = value is null ? 0 : Marshal.StringToCoTaskMemUni(value);
        return 0;
    }
}

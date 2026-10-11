// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The backend field containing the GTK folder entry.</summary>
    private const string FolderNameEntryField = "_folderNameEntry";

    /// <summary>The child folder name used in the probes.</summary>
    private const string ChildName = "child";

    /// <summary>The backend field containing the last observed folder.</summary>
    private const string CurrentFolderField = "_currentFolder";

    /// <summary>The backend selection resolution method.</summary>
    private const string ResolveMethod = "GetSelection";

    /// <summary>The native signal connection method.</summary>
    private const string ConnectMethod = "Connect";

    /// <summary>The chooser's native selection notification.</summary>
    private const string SelectionChangedSignal = "selection-changed";

    /// <summary>The edit followed by selection callback order.</summary>
    private const string EditSelectOrder = "edit-select";

    /// <summary>The selection followed by edit callback order.</summary>
    private const string SelectEditOrder = "select-edit";

    /// <summary>A native GTK entry change signal.</summary>
    /// <param name="entry">The emitting entry.</param>
    /// <param name="data">Unused signal data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FolderEntryChanged(nint entry, nint data);

    /// <summary>A native GObject property notification.</summary>
    /// <param name="instance">The emitting object.</param>
    /// <param name="property">The property specification.</param>
    /// <param name="data">Unused signal data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FolderEntryNotify(nint instance, nint property, nint data);

    /// <summary>Checks acceptance while a folder-change notification is pending.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPendingFolderNavigation(string root)
    {
        const int ShortEntryLimit = 7;
        var oldFolder = Directory.CreateDirectory(Path.Combine(root, "pending-old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(root, "pending-new")).FullName;
        var oldChild = Directory.CreateDirectory(Path.Combine(oldFolder, ChildName)).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, ChildName)).FullName;
        var second = Directory.CreateDirectory(Path.Combine(folder, "second")).FullName;
        var empty = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, []));
        var current = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, [folder]));
        var fresh = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, [child]));
        var stale = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, [oldChild]));
        var mixed = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, [child, oldChild], multiselect: true));
        var multiple = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, [child, second], multiselect: true));
        var native = RunOnGtkWorker(() => ObservePendingFolderNavigation(oldFolder, folder, oldChild, [oldChild], useEntry: false));
        var initial = RunOnGtkWorker(() => ObservePendingFolderNavigation(null, folder, oldChild, [folder]));
        var edited = RunOnGtkWorker(() => ObservePendingFolderNavigation(folder, folder, oldChild, [folder]));
        var vetoFolder = RunOnGtkWorker(() => ExercisePendingNavigationVeto(root, selectChild: false));
        var vetoChild = RunOnGtkWorker(() => ExercisePendingNavigationVeto(root, selectChild: true));
        var reentrant = RunOnGtkWorker(() => ExerciseReentrantNavigationEdit(root));
        var reentrantSelection = RunOnGtkWorker(() => ObserveReentrantNavigationSelection(root, supersede: false));
        var cancelledSelection = RunOnGtkWorker(() => ObserveReentrantNavigationSelection(root, supersede: true));
        var truncated = RunOnGtkWorker(() => ObserveTruncatedSelection(folder, 'x', 0));
        var limited = RunOnGtkWorker(() => ObserveTruncatedSelection(folder, 'x', ShortEntryLimit));
        var coalesced = RunOnGtkWorker(() => ObserveCoalescedPrefixEdit(folder));
        await Assert.That(empty.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(current.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(current.Retry).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(fresh.First).IsEquivalentTo([child], CollectionOrdering.Matching);
        await Assert.That(fresh.Retry).IsEquivalentTo([child], CollectionOrdering.Matching);
        await Assert.That(stale.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(mixed.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(multiple.First).IsEquivalentTo([child, second], CollectionOrdering.Matching);
        await Assert.That(multiple.Retry).IsEquivalentTo([child, second], CollectionOrdering.Matching);
        await Assert.That(native.First).IsEquivalentTo([folder], CollectionOrdering.Matching);
        await Assert.That(initial.First).IsEquivalentTo([oldChild], CollectionOrdering.Matching);
        await Assert.That(edited.First).IsEquivalentTo([oldChild], CollectionOrdering.Matching);
        await Assert.That(vetoFolder.Accepted).IsTrue();
        await Assert.That(vetoFolder.Events).IsEquivalentTo([vetoFolder.Expected, vetoFolder.Expected], CollectionOrdering.Matching);
        await Assert.That(vetoChild.Accepted).IsTrue();
        await Assert.That(vetoChild.Events).IsEquivalentTo([vetoChild.Expected, vetoChild.Expected], CollectionOrdering.Matching);
        await Assert.That(reentrant.Edited).IsTrue();
        await Assert.That(reentrant.Accepted).IsTrue();
        await Assert.That(reentrant.Selected).IsEqualTo(reentrant.Expected);
        await Assert.That(reentrantSelection.SelectedDuringCallback).IsTrue();
        await Assert.That(reentrantSelection.Superseded).IsTrue();
        await Assert.That(reentrantSelection.NativeSelection).IsEquivalentTo([reentrantSelection.Expected], CollectionOrdering.Matching);
        await Assert.That(reentrantSelection.Retry).IsEquivalentTo([reentrantSelection.Expected], CollectionOrdering.Matching);
        await Assert.That(cancelledSelection.SelectedDuringCallback).IsTrue();
        await Assert.That(cancelledSelection.Superseded).IsTrue();
        await Assert.That(cancelledSelection.NativeSelection).IsEquivalentTo([cancelledSelection.Expected], CollectionOrdering.Matching);
        await Assert.That(cancelledSelection.Retry).IsEquivalentTo([cancelledSelection.Expected], CollectionOrdering.Matching);
        await VerifyReentrantClearEdits(root);
        await Assert.That(truncated).IsTrue();
        await Assert.That(RunOnGtkWorker(() => ObserveTruncatedSelection(folder, '界', 0))).IsTrue();
        await Assert.That(limited).IsTrue();
        await Assert.That(coalesced.Edited).IsTrue();
        await Assert.That(coalesced.Text).IsEqualTo(coalesced.ExpectedText);
        await Assert.That(coalesced.Selection).IsEquivalentTo([coalesced.ExpectedSelection], CollectionOrdering.Matching);
    }

    /// <summary>Checks edits and selections performed while GTK clears the old selection.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyReentrantClearEdits(string root)
    {
        var editOnly = RunOnGtkWorker(() => ObserveReentrantClearSelection(root, editOnly: true));
        await Assert.That(editOnly.DuringClear).IsTrue();
        await Assert.That(editOnly.EditedDuringCallback).IsTrue();
        await Assert.That(editOnly.Superseded).IsFalse();
        await Assert.That(editOnly.First).IsEquivalentTo([editOnly.Edited], CollectionOrdering.Matching);
        await VerifyReentrantClearSelection(RunOnGtkWorker(() => ObserveReentrantClearSelection(root)));
        var editThenSelection = RunOnGtkWorker(() => ObserveReentrantClearSelection(root, order: EditSelectOrder));
        var selectionThenEdit = RunOnGtkWorker(() => ObserveReentrantClearSelection(root, order: SelectEditOrder));
        await VerifyMixedClearSelection(editThenSelection, selectionWins: true);
        await VerifyMixedClearSelection(selectionThenEdit, selectionWins: false);
        await VerifyMixedClearSelection(RunOnGtkWorker(() => ObserveReentrantClearSelection(root, order: EditSelectOrder, early: true)), selectionWins: true);
        await VerifyMixedClearSelection(RunOnGtkWorker(() => ObserveReentrantClearSelection(root, order: SelectEditOrder, early: true)), selectionWins: false);
        await VerifyDirectEntryClear(RunOnGtkWorker(() => ObserveReentrantClearSelection(root, manualClear: true)));
        await VerifyDirectEntryClear(RunOnGtkWorker(() => ObserveReentrantClearSelection(root, manualClear: true, early: true)));
        await VerifyDirectEntryClear(RunOnGtkWorker(() => ObserveReentrantClearSelection(root, order: EditSelectOrder, manualClear: true, early: true)));
        var directEdit = RunOnGtkWorker(() => ObserveReentrantClearSelection(root, order: SelectEditOrder, manualClear: true, early: true));
        await Assert.That(directEdit.SelectedDuringCallback).IsTrue();
        await Assert.That(directEdit.EditedDuringCallback).IsTrue();
        await Assert.That(directEdit.NativeSelection.Contains(directEdit.Expected, StringComparer.Ordinal)).IsFalse();
        await Assert.That(directEdit.EntryText).IsEqualTo(directEdit.Edited);
        await Assert.That(directEdit.Retry).IsEquivalentTo([directEdit.Edited], CollectionOrdering.Matching);
        var isolated = RunOnGtkWorker(() => ObserveReentrantClearSelection(root, manualClear: true, isolation: true));
        await VerifyDirectEntryClear(isolated);
        await Assert.That(isolated.Callback.IsolationObservedEmpty).IsTrue();
        await Assert.That(isolated.Callback.IsolationSignalDelivered).IsTrue();
        await Assert.That(isolated.Callback.IsolationAffectedActiveChooser).IsFalse();
    }

    /// <summary>Checks a selection made during the clear triggered directly by an entry edit.</summary>
    /// <param name="result">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDirectEntryClear(
        (bool DuringClear, bool EditedDuringCallback, bool SelectedDuringCallback, bool Superseded, string[] First,
        string[] NativeSelection, string[] Retry, string? EntryText, string Expected, string Edited, ReentrantClearSelection Callback) result)
    {
        await Assert.That(result.DuringClear).IsTrue();
        await Assert.That(result.SelectedDuringCallback).IsTrue();
        await Assert.That(result.NativeSelection).IsEquivalentTo([result.Expected], CollectionOrdering.Matching);
        await Assert.That(result.EntryText).IsEqualTo(Path.GetFileName(result.Expected));
        await Assert.That(result.Retry).IsEquivalentTo([result.Expected], CollectionOrdering.Matching);
    }

    /// <summary>Checks the order and final native state of two reentrant changes.</summary>
    /// <param name="result">The native observations.</param>
    /// <param name="selectionWins">Whether selection followed the edit.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMixedClearSelection(
        (bool DuringClear, bool EditedDuringCallback, bool SelectedDuringCallback, bool Superseded, string[] First,
        string[] NativeSelection, string[] Retry, string? EntryText, string Expected, string Edited, ReentrantClearSelection Callback) result,
        bool selectionWins)
    {
        const int MixedStepCount = 2;
        await Assert.That(result.DuringClear).IsTrue();
        await Assert.That(result.EditedDuringCallback).IsTrue();
        await Assert.That(result.SelectedDuringCallback).IsTrue();
        await Assert.That(result.Callback.Steps.Count).IsEqualTo(MixedStepCount);
        var editStep = result.Callback.Steps[selectionWins ? 0 : 1];
        var selectionStep = result.Callback.Steps[selectionWins ? 1 : 0];
        await Assert.That(editStep.IsEdit).IsTrue();
        await Assert.That(selectionStep.IsEdit).IsFalse();
        await Assert.That(editStep.Text).IsEqualTo(result.Edited);
        await Assert.That(selectionStep.Selection).IsEquivalentTo([result.Expected], CollectionOrdering.Matching);
        if (selectionWins)
        {
            await Assert.That(result.Superseded).IsTrue();
            await Assert.That(result.NativeSelection).IsEquivalentTo([result.Expected], CollectionOrdering.Matching);
            await Assert.That(result.EntryText).IsEqualTo(Path.GetFileName(result.Expected));
            await Assert.That(result.Retry).IsEquivalentTo([result.Expected], CollectionOrdering.Matching);
        }
        else
        {
            await Assert.That(result.NativeSelection.Contains(result.Expected, StringComparer.Ordinal)).IsFalse();
            await Assert.That(result.EntryText).IsEqualTo(result.Edited);
            await Assert.That(result.First).IsEquivalentTo([result.Edited], CollectionOrdering.Matching);
            await Assert.That(result.Retry).IsEquivalentTo([result.Edited], CollectionOrdering.Matching);
        }
    }

    /// <summary>Checks the native clear callback and its resulting selection.</summary>
    /// <param name="selection">The observed selection state.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyReentrantClearSelection(
        (bool DuringClear, bool EditedDuringCallback, bool SelectedDuringCallback, bool Superseded, string[] First,
        string[] NativeSelection, string[] Retry, string? EntryText, string Expected, string Edited, ReentrantClearSelection Callback) selection)
    {
        await Assert.That(selection.DuringClear).IsTrue();
        await Assert.That(selection.SelectedDuringCallback).IsTrue();
        await Assert.That(selection.Superseded).IsTrue();
        await Assert.That(selection.NativeSelection).IsEquivalentTo([selection.Expected], CollectionOrdering.Matching);
        await Assert.That(selection.Retry).IsEquivalentTo([selection.Expected], CollectionOrdering.Matching);
        await Assert.That(selection.EntryText).IsEqualTo(Path.GetFileName(selection.Expected));
    }

    /// <summary>Replaces a native selection from inside the native clear signal.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <param name="editOnly">Whether to edit the entry instead of selecting a replacement.</param>
    /// <param name="order">The order of the mixed changes, if any.</param>
    /// <param name="manualClear">Whether an entry edit initiates the native clear directly.</param>
    /// <param name="early">Whether the probe runs before the backend's handler.</param>
    /// <param name="isolation">Whether to emit a signal from a second chooser during the clear.</param>
    /// <returns>The callback, capture, and selection observations.</returns>
    private static (bool DuringClear, bool EditedDuringCallback, bool SelectedDuringCallback, bool Superseded, string[] First,
        string[] NativeSelection, string[] Retry, string? EntryText, string Expected, string Edited, ReentrantClearSelection Callback)
        ObserveReentrantClearSelection(string root, bool editOnly = false, string? order = null, bool manualClear = false, bool early = false, bool isolation = false)
    {
        var scenario = Directory.CreateDirectory(Path.Combine(root, ClearScenarioName(editOnly, order, manualClear, early, isolation))).FullName;
        var old = Directory.CreateDirectory(Path.Combine(scenario, "old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(scenario, "current")).FullName;
        var initial = Directory.CreateDirectory(Path.Combine(folder, "initial")).FullName;
        var replacement = Directory.CreateDirectory(Path.Combine(folder, "replacement")).FullName;
        var edited = Directory.CreateDirectory(Path.Combine(scenario, "edited")).FullName;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
        using var second = isolation ? new OtherChooserProbe(folder) : null;
        var state = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = state.GetType();
        var currentFolder = type.GetField(CurrentFolderField, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var clearing = type.GetField("_clearingSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var capture = type.GetMethod("CaptureSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var resolve = type.GetMethod(ResolveMethod, BindingFlags.NonPublic | BindingFlags.Instance)!;
        ReentrantClearSelection? callbackState = null;
        var superseded = false;
        string[] first = [];
        string[]? nativeSelection = null;
        string[]? retry = null;
        string? entryText = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder || !SelectChild(window, initial))
            {
                return;
            }

            callbackState = new(state, clearing, FindFolderNameEntry(window), replacement, edited, editOnly, order) { Isolation = second };
            FolderEntryChanged callback = callbackState.Handle;
            var (signal, originalSignal, originalCallback, replaySignal) = ConnectOrderedTestSignals(window, state, callback, early);
            try
            {
                // Supply a stale pre-navigation snapshot so reconciliation reaches the native clear.
                currentFolder.SetValue(state, old);
                Func<List<string>> readStaleSelection = () => callbackState.DuringClear ? new(SelectedNames(window)) : [old];
                var result = manualClear
                    ? Call(EntrySetterName, FindFolderNameEntry(window), edited)
                    : capture.Invoke(state, [FileChooser(window), new List<string> { old }, readStaleSelection, (Func<bool>)(static () => true), null, false]);
                superseded = result is null;
                first = result is Func<Func<bool>, List<string>> resolver ? [.. resolver(static () => false)] : [];
                callbackState.Failure?.Throw();
                nativeSelection = SelectedNames(window);
                entryText = EntryText(FindFolderNameEntry(window));
                retry = [.. (List<string>)resolve.Invoke(state, [FileChooser(window), new List<string>(nativeSelection)])!];
            }
            finally
            {
                DisconnectOrderedTestSignals(window, signal, originalSignal, replaySignal, early);
                GC.KeepAlive(callback);
                GC.KeepAlive(originalCallback);
                NativeMethods.Respond(window, Cancel);
            }
        });
        callbackState?.Failure?.Throw();
        var completed = callbackState ?? throw new InvalidOperationException("The reentrant clear probe did not run.");
        return (completed.DuringClear, completed.Edited, completed.Selected,
            superseded, first, nativeSelection!, retry!, entryText, replacement, edited, completed);
    }

    /// <summary>Names a clear scenario without reusing another scenario's files.</summary>
    /// <param name="editOnly">Whether only an edit occurs.</param>
    /// <param name="order">The mixed callback order.</param>
    /// <param name="manualClear">Whether entry editing starts the clear.</param>
    /// <param name="early">Whether the probe handler runs first.</param>
    /// <param name="isolation">Whether another chooser is involved.</param>
    /// <returns>The scenario directory name.</returns>
    private static string ClearScenarioName(bool editOnly, string? order, bool manualClear, bool early, bool isolation)
    {
        if (isolation)
        {
            return "isolated-clear";
        }

        var name = manualClear ? $"direct-clear-{order ?? "selection"}" : order ?? (editOnly ? "reentrant-clear-edit" : "reentrant-clear");
        return early ? $"early-{name}" : name;
    }

    /// <summary>Restores the backend's original signal handler.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="signal">The probe handler.</param>
    /// <param name="originalSignal">The original backend handler.</param>
    /// <param name="replaySignal">The temporary backend handler.</param>
    /// <param name="early">Whether the backend handler was reordered.</param>
    private static void DisconnectOrderedTestSignals(nint window, nuint signal, nuint originalSignal, nuint replaySignal, bool early)
    {
        window = FileChooser(window);
        DisconnectEntrySignal(window, signal);
        if (!early)
        {
            return;
        }

        DisconnectEntrySignal(window, replaySignal);
        NativeMethods.UnblockTestSignal(window, originalSignal);
    }

    /// <summary>Connects the probe before the backend callback when requested.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="state">The backend entry state.</param>
    /// <param name="callback">The probe callback.</param>
    /// <param name="early">Whether to run the probe before the backend callback.</param>
    /// <returns>The handlers to restore after the probe.</returns>
    private static (nuint Signal, nuint OriginalSignal, Delegate OriginalCallback, nuint ReplaySignal)
        ConnectOrderedTestSignals(nint window, object state, FolderEntryChanged callback, bool early)
    {
        window = FileChooser(window);
        var type = state.GetType();
        var originalSignal = (nuint)type.GetField("_selectionSignal", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(state)!;
        var originalCallback = (Delegate)type.GetField("_selectionChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(state)!;
        if (early)
        {
            NativeMethods.BlockTestSignal(window, originalSignal);
        }

        var signal = (nuint)Call(ConnectMethod, window, SelectionChangedSignal, Marshal.GetFunctionPointerForDelegate(callback), (nint)0, (nint)0, 0)!;
        var replaySignal = early
            ? (nuint)Call(ConnectMethod, window, SelectionChangedSignal, Marshal.GetFunctionPointerForDelegate(originalCallback), (nint)0, (nint)0, 0)!
            : 0;
        return (signal, originalSignal, originalCallback, replaySignal);
    }

    /// <summary>Selects a fresh native child synchronously while navigation updates the entry.</summary>
    /// <param name="root">The temporary test root.</param>
    /// <param name="supersede">Whether the response is superseded when the callback selects the child.</param>
    /// <returns>The callback and resolved selection observations.</returns>
    private static (bool SelectedDuringCallback, bool Superseded, string[] NativeSelection, string[] Retry, string Expected) ObserveReentrantNavigationSelection(string root, bool supersede)
    {
        var scenario = Directory.CreateDirectory(Path.Combine(root, supersede ? "cancelled-reentrant-selection" : "reentrant-selection")).FullName;
        var old = Directory.CreateDirectory(Path.Combine(scenario, "old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(scenario, "current")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, ChildName)).FullName;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, FolderName = old, AddToRecent = false });
        var state = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = state.GetType();
        var currentFolder = type.GetField(CurrentFolderField, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var resolve = type.GetMethod(ResolveMethod, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var capture = type.GetMethod("CaptureSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        ReentrantNativeSelection? selection = null;
        var captured = false;
        var superseded = false;
        string[]? nativeSelection = null;
        string[]? retry = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            selection = new(window, child);
            FolderEntryChanged callback = selection.Handle;
            var signal = (nuint)Call(ConnectMethod, entry, "changed", Marshal.GetFunctionPointerForDelegate(callback), (nint)0, (nint)0, 0)!;
            try
            {
                currentFolder.SetValue(state, old);
                Func<List<string>> readSelection = () => new(SelectedNames(window));
                Func<bool> isCurrent = () => !supersede || selection?.Selected != true;
                var result = capture.Invoke(state, [FileChooser(window), new List<string> { old }, readSelection, isCurrent, null, false]);
                superseded = result is null;
                captured = true;
                selection.Failure?.Throw();
                nativeSelection = SelectedNames(window);
                retry = [.. (List<string>)resolve.Invoke(state, [FileChooser(window), new List<string>(nativeSelection)])!];
            }
            finally
            {
                DisconnectEntrySignal(entry, signal);
                GC.KeepAlive(callback);
                NativeMethods.Respond(window, Cancel);
            }
        });
        selection?.Failure?.Throw();
        if (!captured)
        {
            throw new InvalidOperationException("The reentrant selection probe did not run.");
        }

        return (selection?.Selected == true, superseded, nativeSelection!, retry!, child);
    }

    /// <summary>Edits to a prefix while GTK is batching a programmatic change.</summary>
    /// <param name="folder">The chooser's initial folder.</param>
    /// <returns>The notification and selection observations.</returns>
    private static (bool Edited, string? Text, string[] Selection, string ExpectedText, string ExpectedSelection) ObserveCoalescedPrefixEdit(string folder)
    {
        const string Prefix = "coalesced-prefix";
        const string FullName = "coalesced-prefix-target";
        var replacement = Directory.CreateDirectory(Path.Combine(folder, Prefix)).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(folder, FullName)).FullName;
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = entryState.GetType();
        var update = type.GetMethod("UpdateSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var resolve = type.GetMethod(ResolveMethod, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var edit = new CoalescedPrefixEdit(FullName, Prefix);
        FolderEntryNotify callback = edit.Handle;
        string? observedText = null;
        string[]? observedSelection = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            var signal = (nuint)Call(ConnectMethod, entry, "notify::text", Marshal.GetFunctionPointerForDelegate(callback), (nint)0, (nint)0, 0)!;
            try
            {
                _ = update.Invoke(entryState, [new List<string> { selected }]);
                edit.Failure?.Throw();
                observedText = EntryText(entry);
                observedSelection = [.. (List<string>)resolve.Invoke(entryState, [FileChooser(window), new List<string> { selected }])!];
            }
            finally
            {
                DisconnectEntrySignal(entry, signal);
                GC.KeepAlive(callback);
                NativeMethods.Respond(window, Cancel);
            }
        });
        edit.Failure?.Throw();
        return (edit.Edited, observedText, observedSelection ?? throw new InvalidOperationException("The coalesced edit probe did not resolve a selection."), Prefix, replacement);
    }

    /// <summary>Checks that GTK truncation does not turn a native selection into an entry edit.</summary>
    /// <param name="folder">The chooser's initial folder.</param>
    /// <param name="character">The character repeated in the selected path.</param>
    /// <param name="maximum">The GTK entry character limit, or zero for the default.</param>
    /// <returns>Whether the complete native selection was retained.</returns>
    private static bool ObserveTruncatedSelection(string folder, char character, int maximum)
    {
        const int LongNameLength = 70_000;
        var selected = new List<string> { Path.Combine(folder, new(character, LongNameLength)) };
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = entryState.GetType();
        var update = type.GetMethod("UpdateSelection", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var useEntry = type.GetField("_useEntry", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var lastSelected = type.GetField("_lastSelected", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var retained = false;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            NativeMethods.SetTestEntryMaxLength(entry, maximum);
            _ = update.Invoke(entryState, [selected]);
            var text = EntryText(entry);
            retained = text is not null && text.Length < selected[0].Length && (maximum == 0 || text.Length == maximum) &&
                !(bool)useEntry.GetValue(entryState)! &&
                ((List<string>?)lastSelected.GetValue(entryState))?.SequenceEqual(selected) == true;
            NativeMethods.Respond(window, Cancel);
        });
        return retained;
    }

    /// <summary>Edits the entry synchronously during reconciliation of a pending navigation.</summary>
    /// <param name="root">The fixture root.</param>
    /// <returns>The edit and selection observations.</returns>
    private static (bool Edited, bool Accepted, string Selected, string Expected) ExerciseReentrantNavigationEdit(string root)
    {
        const int AcceptanceTimeout = 40;
        var old = Directory.CreateDirectory(Path.Combine(root, "reentrant-old")).FullName;
        var folder = Directory.CreateDirectory(Path.Combine(root, "reentrant-current")).FullName;
        var replacement = Directory.CreateDirectory(Path.Combine(root, "reentrant-replacement")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = old, AddToRecent = false };
        using var backend = CreateBackend(dialog);
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var currentFolder = entryState.GetType().GetField(CurrentFolderField, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var edit = new ReentrantEntryEdit(replacement);
        var submittedTick = 0;
        nint nativeEntry = 0;
        nuint signal = 0;
        FolderEntryChanged callback = edit.Handle;
        bool shown;
        try
        {
            shown = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
            {
                edit.Failure?.Throw();
                if (message)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (submittedTick == 0)
                {
                    nativeEntry = FindFolderNameEntry(window);
                    if (tick < SelectionTick || nativeEntry == 0 || CurrentFolder(window) != folder)
                    {
                        return;
                    }

                    signal = (nuint)Call(ConnectMethod, nativeEntry, "changed", Marshal.GetFunctionPointerForDelegate(callback), (nint)0, (nint)0, 0)!;
                    currentFolder.SetValue(entryState, old);
                    submittedTick = tick;
                    ClickFolderSelect(window);
                }
                else if (tick == submittedTick + AcceptanceTimeout)
                {
                    NativeMethods.Respond(window, Cancel);
                }
            });
        }
        finally
        {
            DisconnectEntrySignal(nativeEntry, signal);
            GC.KeepAlive(callback);
        }

        edit.Failure?.Throw();
        var names = (string[])Backend.GetProperty("FileNames", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        return (edit.Edited, shown, names.Length == 0 ? string.Empty : names[0], replacement);
    }

    /// <summary>Disconnects an installed test signal while the widget remains alive.</summary>
    /// <param name="entry">The native entry.</param>
    /// <param name="signal">The handler identifier, if installed.</param>
    private static void DisconnectEntrySignal(nint entry, nuint signal)
    {
        if (signal == 0)
        {
            return;
        }

        _ = Call("Disconnect", entry, signal);
    }

    /// <summary>Invokes selection resolution with an intentionally unreported navigation.</summary>
    /// <param name="previous">The previous observed folder, or null before the initial notification.</param>
    /// <param name="folder">The native current folder.</param>
    /// <param name="hint">The older entry value.</param>
    /// <param name="selection">The native selection reported at acceptance.</param>
    /// <param name="multiselect">Whether the chooser permits multiple folders.</param>
    /// <param name="useEntry">Whether the old entry overrides the native selection.</param>
    /// <returns>The initial and retried folder paths.</returns>
    private static (string[] First, string[] Retry) ObservePendingFolderNavigation(
        string? previous,
        string folder,
        string hint,
        List<string> selection,
        bool multiselect = false,
        bool useEntry = true)
    {
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, FolderName = hint, Multiselect = multiselect, AddToRecent = false });
        var entryState = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(backend)!;
        var type = entryState.GetType();
        var currentFolder = type.GetField(CurrentFolderField, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var useEntryField = type.GetField("_useEntry", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var lastSelected = type.GetField("_lastSelected", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var resolve = type.GetMethod(ResolveMethod, BindingFlags.NonPublic | BindingFlags.Instance)!;
        var folderChanged = type.GetMethod("OnFolderChanged", BindingFlags.NonPublic | BindingFlags.Instance)!;
        string[]? names = null;
        string[]? retry = null;
        _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
        {
            if (message || tick < SelectionTick || CurrentFolder(window) != folder)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            _ = Call("SetEntryText", entry, string.Empty);
            _ = Call("SetEntryText", entry, hint);
            currentFolder.SetValue(entryState, previous);
            useEntryField.SetValue(entryState, useEntry);
            if (!useEntry)
            {
                lastSelected.SetValue(entryState, new List<string> { hint });
            }

            names = [.. (List<string>)resolve.Invoke(entryState, [FileChooser(window), selection])!];
            _ = folderChanged.Invoke(entryState, [FileChooser(window), (nint)0]);
            retry = [.. (List<string>)resolve.Invoke(entryState, [FileChooser(window), new List<string> { folder }])!];
            NativeMethods.Respond(window, Cancel);
        });
        return (names ?? throw new InvalidOperationException("The pending navigation probe did not resolve a selection."), retry!);
    }

    /// <summary>Native GTK calls used by the folder-name regression.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets a GTK entry's maximum length.</summary>
        /// <param name="entry">The entry widget.</param>
        /// <param name="length">The maximum character count.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_entry_set_max_length")]
        internal static partial void SetTestEntryMaxLength(nint entry, int length);

        /// <summary>Blocks the backend handler while its ordered replacement is connected.</summary>
        /// <param name="instance">The emitting object.</param>
        /// <param name="signal">The handler identifier.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handler_block")]
        internal static partial void BlockTestSignal(nint instance, nuint signal);

        /// <summary>Restores the backend handler before chooser teardown.</summary>
        /// <param name="instance">The emitting object.</param>
        /// <param name="signal">The handler identifier.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handler_unblock")]
        internal static partial void UnblockTestSignal(nint instance, nuint signal);

        /// <summary>Emits a no-argument GTK signal synchronously.</summary>
        /// <param name="instance">The emitting object.</param>
        /// <param name="signal">The signal name.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_emit_by_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void EmitTestSignal(nint instance, string signal);
    }

    /// <summary>Replaces a selection only while the backend's native clear is on the stack.</summary>
    /// <param name="state">The entry state under test.</param>
    /// <param name="clearing">The native clear guard field.</param>
    /// <param name="entry">The folder entry.</param>
    /// <param name="replacement">The desired child folder.</param>
    /// <param name="edited">The edited folder path.</param>
    /// <param name="editOnly">Whether to edit instead of selecting.</param>
    /// <param name="order">The order of the mixed changes, if any.</param>
    private sealed class ReentrantClearSelection(object state, FieldInfo clearing, nint entry, string replacement, string edited, bool editOnly, string? order)
    {
        /// <summary>Gets the optional second chooser used by the isolation probe.</summary>
        public OtherChooserProbe? Isolation { get; init; }

        /// <summary>Gets the state after each ordered operation.</summary>
        public List<(bool IsEdit, string? Text, string[] Selection)> Steps { get; } = [];

        /// <summary>Gets whether the callback ran inside the native clear.</summary>
        public bool DuringClear { get; private set; }

        /// <summary>Gets whether the edit was visible before the next operation.</summary>
        public bool Edited { get; private set; }

        /// <summary>Gets whether the replacement was visible in the callback.</summary>
        public bool Selected { get; private set; }

        /// <summary>Gets whether the active clear had observed an empty selection.</summary>
        public bool IsolationObservedEmpty { get; private set; }

        /// <summary>Gets whether the other chooser received its signal.</summary>
        public bool IsolationSignalDelivered { get; private set; }

        /// <summary>Gets whether the other chooser altered the active clear.</summary>
        public bool IsolationAffectedActiveChooser { get; private set; }

        /// <summary>Gets a failure captured at the native boundary.</summary>
        public ExceptionDispatchInfo? Failure { get; private set; }

        /// <summary>Attempts the replacement once while the native clear is active.</summary>
        /// <param name="chooser">The emitting chooser.</param>
        /// <param name="data">The unused signal data.</param>
        public void Handle(nint chooser, nint data)
        {
            GC.KeepAlive(data);
            if (DuringClear || Failure is not null)
            {
                return;
            }

            try
            {
                if ((bool)clearing.GetValue(state)!)
                {
                    DuringClear = true;
                    if (Isolation is not null)
                    {
                        ProbeOtherChooser();
                    }

                    if (editOnly || order == EditSelectOrder)
                    {
                        _ = Call(EntrySetterName, entry, edited);
                        Edited = string.Equals(EntryText(entry), edited, StringComparison.Ordinal);
                        Steps.Add((true, EntryText(entry), SelectedNames(chooser)));
                    }

                    if (!editOnly)
                    {
                        Selected = SelectChild(chooser, replacement);
                        Steps.Add((false, EntryText(entry), SelectedNames(chooser)));
                    }

                    if (order == SelectEditOrder)
                    {
                        _ = Call(EntrySetterName, entry, edited);
                        Edited = string.Equals(EntryText(entry), edited, StringComparison.Ordinal);
                        Steps.Add((true, EntryText(entry), SelectedNames(chooser)));
                    }
                }
            }
            catch (Exception exception)
            {
                Failure = ExceptionDispatchInfo.Capture(exception);
            }
        }

        /// <summary>Emits an unrelated chooser signal while the active clear hook is installed.</summary>
        private void ProbeOtherChooser()
        {
            var empty = state.GetType().GetField("_clearReportedEmpty", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var other = Isolation!;
            var revision = other.State.GetType().GetProperty("Revision", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var previousRevision = (long)revision.GetValue(other.State)!;
            IsolationObservedEmpty = (bool)empty.GetValue(state)!;
            empty.SetValue(state, false);
            try
            {
                other.EmitSelectionChanged();
                IsolationSignalDelivered = (long)revision.GetValue(other.State)! > previousRevision;
                IsolationAffectedActiveChooser = (bool)empty.GetValue(state)!;
            }
            finally
            {
                empty.SetValue(state, IsolationObservedEmpty);
            }
        }
    }

    /// <summary>Owns a second chooser for testing a signal emitted during another chooser's clear.</summary>
    private sealed class OtherChooserProbe : IDisposable
    {
        /// <summary>The owned backend.</summary>
        private readonly IDisposable _backend;

        /// <summary>The native chooser owned by the backend.</summary>
        private readonly nint _chooser;

        /// <summary>Initializes a new instance of the <see cref="OtherChooserProbe"/> class.</summary>
        /// <param name="folder">The initial directory.</param>
        public OtherChooserProbe(string folder)
        {
            _backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
            _chooser = FileChooser((nint)Backend.GetField("_dialog", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_backend)!);
            State = Backend.GetField(FolderNameEntryField, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_backend)!;
        }

        /// <summary>Gets the second entry state.</summary>
        public object State { get; }

        /// <summary>Emits a selection notification from the second chooser.</summary>
        public void EmitSelectionChanged() => NativeMethods.EmitTestSignal(_chooser, SelectionChangedSignal);

        /// <inheritdoc/>
        public void Dispose() => _backend.Dispose();
    }

    /// <summary>Replaces the notified value once, containing errors at the native boundary.</summary>
    /// <param name="expected">The value that triggers the edit.</param>
    /// <param name="replacement">The prefix to insert.</param>
    private sealed class CoalescedPrefixEdit(string expected, string replacement)
    {
        /// <summary>Gets whether the replacement was made.</summary>
        public bool Edited { get; private set; }

        /// <summary>Gets a failure captured at the native callback boundary.</summary>
        public ExceptionDispatchInfo? Failure { get; private set; }

        /// <summary>Performs the replacement while the outer GTK change is active.</summary>
        /// <param name="entry">The emitting entry.</param>
        /// <param name="property">The property specification.</param>
        /// <param name="data">The unused signal data.</param>
        public void Handle(nint entry, nint property, nint data)
        {
            GC.KeepAlive(property);
            GC.KeepAlive(data);
            if (Edited || Failure is not null)
            {
                return;
            }

            try
            {
                var text = EntryText(entry);
                if (string.Equals(text, expected, StringComparison.Ordinal))
                {
                    Edited = true;
                    _ = Call(EntrySetterName, entry, replacement);
                }
            }
            catch (Exception exception)
            {
                Failure = ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Selects a child once and contains exceptions at the native signal boundary.</summary>
    /// <param name="chooser">The chooser that owns the entry.</param>
    /// <param name="child">The desired child folder.</param>
    private sealed class ReentrantNativeSelection(nint chooser, string child)
    {
        /// <summary>Whether the callback has attempted a selection.</summary>
        private bool _attempted;

        /// <summary>Gets whether GTK reported the child selected inside the callback.</summary>
        public bool Selected { get; private set; }

        /// <summary>Gets a failure captured at the native callback boundary.</summary>
        public ExceptionDispatchInfo? Failure { get; private set; }

        /// <summary>Selects the child during the first entry change.</summary>
        /// <param name="entry">The emitting entry.</param>
        /// <param name="data">The unused signal data.</param>
        public void Handle(nint entry, nint data)
        {
            GC.KeepAlive(entry);
            GC.KeepAlive(data);
            if (_attempted)
            {
                return;
            }

            _attempted = true;
            try
            {
                Selected = SelectChild(chooser, child);
            }
            catch (Exception exception)
            {
                Failure = ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Contains errors at the native signal boundary while editing the entry once.</summary>
    /// <param name="replacement">The desired replacement text.</param>
    private sealed class ReentrantEntryEdit(string replacement)
    {
        /// <summary>Gets whether the signal performed its edit.</summary>
        public bool Edited { get; private set; }

        /// <summary>Gets a failure captured at the native callback boundary.</summary>
        public ExceptionDispatchInfo? Failure { get; private set; }

        /// <summary>Edits the entry only during the first signal.</summary>
        /// <param name="entry">The emitting entry.</param>
        /// <param name="data">The unused signal data.</param>
        public void Handle(nint entry, nint data)
        {
            GC.KeepAlive(data);
            if (Edited)
            {
                return;
            }

            Edited = true;
            try
            {
                _ = Call(EntrySetterName, entry, replacement);
            }
            catch (Exception exception)
            {
                Failure = ExceptionDispatchInfo.Capture(exception);
            }
        }
    }
}

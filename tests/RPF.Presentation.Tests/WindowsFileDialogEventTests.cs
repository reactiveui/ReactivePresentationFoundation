// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the preparatory Windows file-dialog event sink with fake Shell interfaces.</summary>
public sealed partial class WindowsFileDialogEventTests
{
    /// <summary>The accepted-selection scenario.</summary>
    private const string AcceptScenario = "accept";

    /// <summary>The veto scenario.</summary>
    private const string VetoScenario = "veto";

    /// <summary>The throwing-handler scenario.</summary>
    private const string ThrowScenario = "throw";

    /// <summary>The name-read failure scenario.</summary>
    private const string NamesScenario = "names";

    /// <summary>The filter-read failure scenario.</summary>
    private const string IndexScenario = "index";

    /// <summary>The confirmation rejection scenario.</summary>
    private const string PromptScenario = "prompt";

    /// <summary>The missing-file rejection scenario.</summary>
    private const string MissingScenario = "missing";

    /// <summary>The window-query reentrancy scenario.</summary>
    private const string WindowScenario = "window";

    /// <summary>The original file name.</summary>
    private const string PreviousName = "previous";

    /// <summary>The name assigned during the Shell window query.</summary>
    private const string WindowName = "window-name";

    /// <summary>The name assigned during Shell result retrieval.</summary>
    private const string ReentrantName = "reentrant";

    /// <summary>The parsing name returned by the fake Shell item.</summary>
    private const string SelectedName = "C:\\selected.txt";

    /// <summary>The index installed during result retrieval.</summary>
    private const int ReentrantIndex = 3;

    /// <summary>The selected Shell filter index.</summary>
    private const int SelectedIndex = 4;

    /// <summary>The index installed during the filter read.</summary>
    private const int MutatedIndex = 5;

    /// <summary>The fake Shell dialog window.</summary>
    private const int DialogWindow = 42;

    /// <summary>The fake native failure.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>Open and save callbacks publish or roll back the expected selection.</summary>
    /// <param name="save">Whether the fake dialog exposes save-dialog results.</param>
    /// <param name="scenario">The acceptance, veto or failure scenario.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, AcceptScenario)]
    [Arguments(true, AcceptScenario)]
    [Arguments(false, VetoScenario)]
    [Arguments(true, VetoScenario)]
    [Arguments(false, ThrowScenario)]
    [Arguments(true, ThrowScenario)]
    [Arguments(false, NamesScenario)]
    [Arguments(true, NamesScenario)]
    [Arguments(false, IndexScenario)]
    [Arguments(true, IndexScenario)]
    [Arguments(true, PromptScenario)]
    [Arguments(false, MissingScenario)]
    public async Task CallbackHandlesOpenAndSaveSelections(bool save, string scenario)
    {
        var result = InvokeCallback(save, scenario);
        var accepts = scenario == AcceptScenario;
        var notifies = scenario is AcceptScenario or VetoScenario or ThrowScenario;
        var rejectedName = scenario == NamesScenario ? ReentrantName : PreviousName;
        await Assert.That(result.HResult).IsEqualTo(scenario is VetoScenario or PromptScenario or MissingScenario ? 1 : 0);
        await Assert.That(result.Model.FileName).IsEqualTo(accepts ? SelectedName : rejectedName);
        await Assert.That(result.Model.FilterIndex).IsEqualTo(accepts ? SelectedIndex : ReentrantIndex);
        await VerifyCallbackReads(result, scenario, notifies);
    }

    /// <summary>A failed result read retains mutations performed after the Shell window query.</summary>
    /// <param name="save">Whether to use the save-result path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedResultReadRetainsResultReaderSelection(bool save)
    {
        var result = InvokeCallback(save, WindowScenario);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Model.FileName).IsEqualTo(ReentrantName);
        await Assert.That(result.Model.FilterIndex).IsEqualTo(ReentrantIndex);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.FilterReads).IsEqualTo(0);
    }

    /// <summary>Open and save callbacks preserve null Shell names before acceptance rollback.</summary>
    /// <param name="save">Whether to use the single-result save path.</param>
    /// <param name="scenario">The acceptance, veto or throwing-handler scenario.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, AcceptScenario)]
    [Arguments(false, VetoScenario)]
    [Arguments(false, ThrowScenario)]
    [Arguments(true, AcceptScenario)]
    [Arguments(true, VetoScenario)]
    [Arguments(true, ThrowScenario)]
    public async Task NullDisplayNamePreservesShapeAndRollback(bool save, string scenario)
    {
        var result = InvokeCallback(save, scenario, nullName: true);
        var accepts = scenario == AcceptScenario;
        await Assert.That(result.HResult).IsEqualTo(scenario == VetoScenario ? 1 : 0);
        await Assert.That(result.Model.FileName).IsEqualTo(accepts ? null : PreviousName);
        await Assert.That(result.Model.FileNames is [null]).IsEqualTo(accepts);
        await Assert.That(result.ObservedName).IsNull();
        await Assert.That(result.NullNameObserved).IsTrue();
        await Assert.That(result.Notifications).IsEqualTo(1);
    }

    /// <summary>Default open-file validation restores a null Shell name before notifying FileOk.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullOpenFileNameWithValidationRestoresPreviousSelection()
    {
        var result = InvokeCallback(false, AcceptScenario, nullName: true, validateNames: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Model.FileName).IsEqualTo(PreviousName);
        await Assert.That(result.Model.FileNames is [null]).IsFalse();
        await Assert.That(result.Notifications).IsEqualTo(0);
    }

    /// <summary>Default save validation keeps a null Shell name when no extension or existence check changes it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullSaveFileNameWithValidationPublishesNullSelection()
    {
        var result = InvokeCallback(true, AcceptScenario, nullName: true, validateNames: true);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Model.FileName).IsNull();
        await Assert.That(result.Model.FileNames is [null]).IsTrue();
        await Assert.That(result.NullNameObserved).IsTrue();
        await Assert.That(result.Notifications).IsEqualTo(1);
    }

    /// <summary>Configured extension processing closes after restoring a null Shell selection.</summary>
    /// <param name="save">Whether to exercise a save callback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullNameWithDefaultExtensionRollsBackBeforeFileOk(bool save)
    {
        var result = InvokeCallback(save, AcceptScenario, nullName: true, validateNames: true, defaultExtension: "txt");
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Model.FileName).IsEqualTo(PreviousName);
        await Assert.That(result.Model.FilterIndex).IsEqualTo(ReentrantIndex);
        await Assert.That(result.Notifications).IsEqualTo(0);
    }

    /// <summary>Other Shell events return WPF's default responses and prior pump failures suppress FileOk.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherCallbacksUseDefaultResponses()
    {
        const int ResponseIndex = 2;
        var (sink, contract, state) = CreateSink(new(save: false, scenario: AcceptScenario));
        var changing = (int)contract.GetMethod("OnFolderChanging")!.Invoke(sink, [nint.Zero, nint.Zero])!;
        await Assert.That(changing).IsEqualTo(unchecked((int)0x80004001));
        foreach (var name in new[] { "OnFolderChange", "OnSelectionChange", "OnTypeChange" })
        {
            await Assert.That((int)contract.GetMethod(name)!.Invoke(sink, [nint.Zero])!).IsEqualTo(0);
        }

        foreach (var name in new[] { "OnShareViolation", "OnOverwrite" })
        {
            object[] arguments = [nint.Zero, nint.Zero, uint.MaxValue];
            await Assert.That((int)contract.GetMethod(name)!.Invoke(sink, arguments)!).IsEqualTo(0);
            await Assert.That((uint)arguments[ResponseIndex]).IsEqualTo(0U);
        }

        _ = state.GetType().GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(state, [new InvalidOperationException("dispatcher failure")]);
        await Assert.That((int)contract.GetMethod("OnFileOk")!.Invoke(sink, [nint.Zero])!).IsEqualTo(1);
    }

    /// <summary>Checks the callbacks and Shell reads made by a selection scenario.</summary>
    /// <param name="result">The observed state.</param>
    /// <param name="scenario">The configured scenario.</param>
    /// <param name="notifies">Whether FileOk should run.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCallbackReads(TestContext result, string scenario, bool notifies)
    {
        await Assert.That(result.Notifications).IsEqualTo(notifies ? 1 : 0);
        await Assert.That(result.ObservedName).IsEqualTo(notifies ? SelectedName : null);
        await Assert.That(result.WindowReads).IsEqualTo(1);
        await Assert.That(result.ResultReads).IsEqualTo(1);
        await Assert.That(result.FilterReads).IsEqualTo(scenario == NamesScenario ? 0 : 1);
        await Assert.That(result.PromptReads).IsEqualTo(scenario == PromptScenario ? 1 : 0);
        await Assert.That(result.MessageReads).IsEqualTo(scenario == MissingScenario ? 1 : 0);
        await Assert.That(result.PresenterWindow).IsEqualTo(scenario is PromptScenario or MissingScenario ? (nint)DialogWindow : 0);
    }

    /// <summary>Creates a fake Shell dialog and invokes the actual managed event interface.</summary>
    /// <param name="save">Whether to expose the single-result path.</param>
    /// <param name="scenario">The configured test scenario.</param>
    /// <param name="nullName">Whether GetDisplayName returns a null pointer with S_OK.</param>
    /// <param name="validateNames">Whether name validation is enabled.</param>
    /// <param name="defaultExtension">The optional extension candidate.</param>
    /// <returns>The observed callback state.</returns>
    private static unsafe TestContext InvokeCallback(bool save, string scenario, bool nullName = false, bool validateNames = false, string? defaultExtension = null)
    {
        const int LastSlot = 27;
        Span<nint> slots = stackalloc nint[LastSlot + 1];
        slots.Clear();
        slots[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&Query;
        slots[2] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        slots[3] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindow;
        slots[5] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetName;
        slots[6] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetFilterIndex;
        slots[7] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetCount;
        slots[8] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetItem;
        slots[20] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetResult;
        slots[LastSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetResult;
        var context = new TestContext(save, scenario) { NullName = nullName };
        context.Model.ValidateNames |= validateNames;
        if (defaultExtension is not null)
        {
            context.Model.DefaultExt = defaultExtension;
            context.Model.CheckFileExists = false;
        }

        var handle = GCHandle.Alloc(context);
        try
        {
            fixed (nint* table = slots)
            {
                Span<nint> instance = [(nint)table, GCHandle.ToIntPtr(handle)];
                fixed (nint* pointer = instance)
                {
                    var (sink, contract, _) = CreateSink(context);
                    context.HResult = (int)contract.GetMethod("OnFileOk")!.Invoke(sink, [(nint)pointer])!;
                }
            }

            return context;
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>Constructs the event sink with test confirmation and error presenters.</summary>
    /// <param name="context">The test model and observations.</param>
    /// <returns>The sink, event interface and dispatcher failure state.</returns>
    private static (object Sink, Type Contract, object State) CreateSink(TestContext context)
    {
        var assembly = typeof(OpenFolderDialog).Assembly;
        var stateType = assembly.GetType("Microsoft.Win32.WindowsFolderDialogCallbackState", throwOnError: true)!;
        var sinkType = assembly.GetType("Microsoft.Win32.WindowsFileDialogEvents", throwOnError: true)!;
        var contract = assembly.GetType("Microsoft.Win32.IWindowsFolderDialogEvents", throwOnError: true)!;
        var state = Activator.CreateInstance(stateType, nonPublic: true)!;
        Func<nint, string, bool> confirm = (window, _) =>
        {
            context.PromptReads++;
            context.PresenterWindow = window;
            return false;
        };
        Action<nint, string> message = (window, _) =>
        {
            context.MessageReads++;
            context.PresenterWindow = window;
        };
        var sink = Activator.CreateInstance(
            sinkType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            [context.Model, state, confirm, message],
            null)!;
        return (sink, contract, state);
    }

    /// <summary>Retrieves the shared state attached to the fake COM object.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <returns>The test state.</returns>
    private static unsafe TestContext Context(nint instance) => (TestContext)GCHandle.FromIntPtr(((nint*)instance)[1]).Target!;

    /// <summary>Returns the fake window and, for open dialogs, open-dialog interfaces.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="id">The requested interface ID.</param>
    /// <param name="result">The interface output.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Query(nint instance, Guid* id, nint* result)
    {
        var isWindow = *id == new Guid("00000114-0000-0000-c000-000000000046");
        var isOpen = *id == new Guid("d57c7288-d4ad-4768-be02-9d969532d960");
        if (!isWindow && (!isOpen || Context(instance).Save))
        {
            *result = 0;
            return unchecked((int)0x80004002);
        }

        *result = instance;
        return 0;
    }

    /// <summary>Releases the fake interface.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <returns>The synthetic reference count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Release(nint instance) => 1;

    /// <summary>Records the Shell window query.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="window">The window output.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetWindow(nint instance, nint* window)
    {
        var context = Context(instance);
        context.WindowReads++;
        if (context.Scenario is WindowScenario or CountFailureScenario or ItemFailureScenario or DisplayNameFailureScenario or FilterFailureScenario)
        {
            context.Model.FileName = WindowName;
        }

        *window = DialogWindow;
        return 0;
    }

    /// <summary>Returns a fake Shell result and performs a reentrant model update.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="result">The item or array output.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetResult(nint instance, nint* result)
    {
        var context = Context(instance);
        context.ResultReads++;
        context.Model.FileName = ReentrantName;
        context.Model.FilterIndex = ReentrantIndex;
        var fails = context.Scenario is NamesScenario or WindowScenario;
        *result = fails ? 0 : instance;
        return fails ? Failure : 0;
    }

    /// <summary>Returns one selected item.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="count">The item count output.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetCount(nint instance, uint* count)
    {
        if (FailEnumerationStage(instance, CountFailureScenario))
        {
            *count = 0;
            return Failure;
        }

        *count = 1;
        return 0;
    }

    /// <summary>Returns the selected fake Shell item.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="index">The item index.</param>
    /// <param name="item">The item output.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetItem(nint instance, uint index, nint* item)
    {
        if (FailEnumerationStage(instance, ItemFailureScenario))
        {
            *item = 0;
            return Failure;
        }

        *item = instance;
        return 0;
    }

    /// <summary>Returns a Shell parsing name allocated with COM task memory.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="format">The requested name format.</param>
    /// <param name="name">The name output.</param>
    /// <returns>A successful HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetName(nint instance, uint format, nint* name)
    {
        if (FailEnumerationStage(instance, DisplayNameFailureScenario))
        {
            *name = 0;
            return Failure;
        }

        const uint ShellParsingName = 0x80028000;
        if (format != ShellParsingName)
        {
            return Failure;
        }

        *name = Context(instance).NullName ? 0 : Marshal.StringToCoTaskMemUni(SelectedName);
        return 0;
    }

    /// <summary>Returns or fails the Shell filter read after a reentrant update.</summary>
    /// <param name="instance">The fake interface.</param>
    /// <param name="index">The index output.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetFilterIndex(nint instance, uint* index)
    {
        var context = Context(instance);
        context.FilterReads++;
        if (FailEnumerationStage(instance, FilterFailureScenario))
        {
            *index = SelectedIndex;
            return Failure;
        }

        context.Model.FilterIndex = MutatedIndex;
        *index = SelectedIndex;
        return context.Scenario == IndexScenario ? Failure : 0;
    }

    /// <summary>Records the fake dialog model and callback observations.</summary>
    private sealed class TestContext
    {
        /// <summary>The filter index before the callback.</summary>
        private const int PreviousIndex = 2;

        /// <summary>Initializes a new instance of the <see cref="TestContext"/> class.</summary>
        /// <param name="save">Whether to use a save-dialog model.</param>
        /// <param name="scenario">The configured result scenario.</param>
        internal TestContext(bool save, string scenario)
        {
            Save = save;
            Scenario = scenario;
            Model = save ? new SaveFileDialog() : new OpenFileDialog();
            Model.FileName = PreviousName;
            Model.FilterIndex = PreviousIndex;
            Model.ValidateNames = scenario is PromptScenario or MissingScenario;
            if (scenario == PromptScenario)
            {
                ((SaveFileDialog)Model).CreatePrompt = true;
            }

            Model.FileOk += (_, args) =>
            {
                Notifications++;
                ObservedName = Model.FileName;
                NullNameObserved = Model.FileName is null && Model.FileNames is [null];
                if (Scenario is ThrowScenario or VetoScenario)
                {
                    Model.FileName = "handler";
                    Model.FilterIndex = MutatedIndex;
                }

                if (Scenario == ThrowScenario)
                {
                    throw new InvalidOperationException("Simulated FileOk failure.");
                }

                args.Cancel = Scenario == VetoScenario;
            };
        }

        /// <summary>Gets or sets whether the Shell returns a null display-name pointer.</summary>
        internal bool NullName { get; set; }

        /// <summary>Gets or sets whether FileOk observed the null selection element.</summary>
        internal bool NullNameObserved { get; set; }

        /// <summary>Gets whether the model is a save dialog.</summary>
        internal bool Save { get; }

        /// <summary>Gets the configured scenario.</summary>
        internal string Scenario { get; }

        /// <summary>Gets the dialog model.</summary>
        internal FileDialog Model { get; }

        /// <summary>Gets or sets the callback result.</summary>
        internal int HResult { get; set; }

        /// <summary>Gets or sets the FileOk count.</summary>
        internal int Notifications { get; set; }

        /// <summary>Gets or sets the selected name observed by FileOk.</summary>
        internal string? ObservedName { get; set; }

        /// <summary>Gets or sets the native window-query count.</summary>
        internal int WindowReads { get; set; }

        /// <summary>Gets or sets the native result-read count.</summary>
        internal int ResultReads { get; set; }

        /// <summary>Gets or sets the native filter-read count.</summary>
        internal int FilterReads { get; set; }

        /// <summary>Gets or sets the confirmation-prompt count.</summary>
        internal int PromptReads { get; set; }

        /// <summary>Gets or sets the validation-message count.</summary>
        internal int MessageReads { get; set; }

        /// <summary>Gets or sets the window passed to a presenter.</summary>
        internal nint PresenterWindow { get; set; }
    }
}

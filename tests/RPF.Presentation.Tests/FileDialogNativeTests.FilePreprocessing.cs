// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <content>Exercises managed filter replacement after the native chooser captured its filters.</content>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The managed filter after the chooser captured its original filters.</summary>
    private const string ShortenedNativeFileFilter = "Text|*.txt";

    /// <summary>A shortened managed filter rolls back a single native acceptance before FileOk.</summary>
    /// <param name="save">Whether to exercise a save chooser.</param>
    /// <param name="owned">Whether to use an explicit managed owner with the lifecycle test host.</param>
    /// <param name="validate">Whether to perform managed preprocessing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, true)]
    [Arguments(true, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, true, true)]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, true, false)]
    public async Task NativeFileFilterShorteningPreservesCallbackBoundary(bool save, bool owned, bool validate)
    {
        if (!NativeFilePreprocessingEnabled())
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1, RPF_FILE_PREPROCESSING_TESTS=1.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-file-filter-shortening-");
        var previous = Path.Combine(root.FullName, "previous.txt");
        var selected = Path.Combine(root.FullName, "selected.txt");
        await File.WriteAllTextAsync(previous, "previous");
        await File.WriteAllTextAsync(selected, "selected");
        var dialog = CreateNativePreprocessingDialog(save, validate, previous, root.FullName);
        var caller = Dispatcher.CurrentDispatcher;
        var callbacks = 0;
        var callbackThread = true;
        dialog.FileOk += (_, _) =>
        {
            callbacks++;
            callbackThread &= caller.CheckAccess();
        };
        var driver = new FileFilterShorteningDriver(dialog, caller, selected, root.FullName);
        bool? result;
        try
        {
            result = ShowNativePreprocessingDialog(dialog, owned, driver);
        }
        finally
        {
            driver.KeepObserverAlive();
            await TestContext.Current!.OutputWriter.WriteLineAsync(
                $"FILTER-SHORTENING-FINALLY root={root.FullName} submissions={driver.Submissions} responses={driver.Responses} changedWhileOpen={driver.ChangedWhileOpen}");
        }

        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"FILTER-SHORTENING root={root.FullName} save={save} owned={owned} validate={validate} result={result} " +
            $"submissions={driver.Submissions} responses={driver.Responses} callbacks={callbacks} name={dialog.FileName} index={dialog.FilterIndex}");
        await Assert.That(driver.Submissions).IsEqualTo(1);
        await Assert.That(driver.Responses).IsEqualTo(1);
        await Assert.That(driver.TimedOut).IsFalse();
        await Assert.That(driver.ChangedWhileOpen).IsTrue();
        await Assert.That(result).IsTrue();
        await Assert.That(callbacks).IsEqualTo(validate ? 0 : 1);
        await Assert.That(callbackThread).IsTrue();
        await AssertNativePreprocessingSelection(dialog, validate, previous, selected);
    }

    /// <summary>Uses a scoped lifecycle host without creating an application or claiming native parenting.</summary>
    /// <param name="dialog">The file model.</param>
    /// <param name="owned">Whether to supply a managed owner.</param>
    /// <param name="driver">The native response driver.</param>
    /// <returns>The modal result.</returns>
    private static bool? ShowNativePreprocessingDialog(FileDialog dialog, bool owned, FileFilterShorteningDriver driver)
    {
        if (!owned)
        {
            return Drive(() => dialog.ShowDialog(), driver.Step);
        }

        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new FilePreprocessingOwnerFactory();
        var owner = new Window();
        try
        {
            owner.Show();
            return Drive(() => dialog.ShowDialog(owner), driver.Step);
        }
        finally
        {
            try
            {
                owner.Close();
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
            }
        }
    }

    /// <summary>Checks complete publication or rollback after the native chooser closes.</summary>
    /// <param name="dialog">The managed model.</param>
    /// <param name="validate">Whether preprocessing failed before FileOk.</param>
    /// <param name="previous">The rollback selection.</param>
    /// <param name="selected">The native selected file.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertNativePreprocessingSelection(FileDialog dialog, bool validate, string previous, string selected)
    {
        await Assert.That(dialog.FileName).IsEqualTo(validate ? previous : selected);
        await Assert.That(dialog.FileNames).IsEquivalentTo(new[] { validate ? previous : selected });
        await Assert.That(dialog.FilterIndex).IsEqualTo(validate ? 1 : SecondFilter);
        await Assert.That(dialog.Filter).IsEqualTo(ShortenedNativeFileFilter);
    }

    /// <summary>Checks explicit opt-in for this isolated native fixture.</summary>
    /// <returns>Whether native automation is authorized by the environment.</returns>
    private static bool NativeFilePreprocessingEnabled() => OperatingSystem.IsLinux() &&
        Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") == "1" &&
        Environment.GetEnvironmentVariable("RPF_FILE_PREPROCESSING_TESTS") == "1";

    /// <summary>Creates a model before GTK snapshots its two filters.</summary>
    /// <param name="save">Whether to create a save model.</param>
    /// <param name="validate">Whether managed preprocessing is enabled.</param>
    /// <param name="previous">The rollback selection.</param>
    /// <param name="directory">The initial native directory.</param>
    /// <returns>The configured model.</returns>
    private static FileDialog CreateNativePreprocessingDialog(bool save, bool validate, string previous, string directory)
    {
        FileDialog dialog = save ? new SaveFileDialog { OverwritePrompt = false, CreateTestFile = false } : new OpenFileDialog();
        dialog.FileName = previous;
        dialog.InitialDirectory = directory;
        dialog.Filter = "Text|*.txt|All|*.*";
        dialog.AddToRecent = false;
        dialog.ValidateNames = validate;
        dialog.AddExtension = false;
        return dialog;
    }

    /// <summary>Supplies a managed owner lifecycle independently of application shutdown.</summary>
    private sealed class FilePreprocessingOwnerFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new FilePreprocessingOwnerHost();
    }

    /// <summary>Models a live managed owner without an operating-system parent window.</summary>
    private sealed class FilePreprocessingOwnerHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Submits one response after native readiness and caller-owned filter replacement.</summary>
    /// <param name="dialog">The managed model.</param>
    /// <param name="caller">The owning dispatcher.</param>
    /// <param name="selected">The intended native selection.</param>
    /// <param name="directory">The expected native folder.</param>
    private sealed class FileFilterShorteningDriver(FileDialog dialog, Dispatcher caller, string selected, string directory)
    {
        /// <summary>The rooted response observer.</summary>
        private VetoResponseHandler? _observer;

        /// <summary>Whether the native filter was selected.</summary>
        private bool _filterSet;

        /// <summary>The native second-filter pointer retained by the chooser.</summary>
        private nint _selectedFilter;

        /// <summary>Gets the number of deliberate native submissions.</summary>
        internal int Submissions { get; private set; }

        /// <summary>Gets the observed native acceptance responses.</summary>
        internal int Responses { get; private set; }

        /// <summary>Gets whether the caller changed the model while the visible chooser retained its second filter.</summary>
        internal bool ChangedWhileOpen { get; private set; }

        /// <summary>Gets whether automation exhausted its deadline.</summary>
        internal bool TimedOut { get; private set; }

        /// <summary>Drives a ready chooser without repeating the native response.</summary>
        /// <param name="window">The native window.</param>
        /// <param name="message">Whether a validation message is displayed.</param>
        /// <param name="tick">The current automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick >= MaximumTicks - 1)
            {
                TimedOut = true;
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (Submissions != 0 || tick < SelectionTick || CurrentFolder(window) != directory)
            {
                return;
            }

            if (!_filterSet)
            {
                var filters = NativeMethods.Filters(window);
                _selectedFilter = Marshal.ReadIntPtr(Marshal.ReadIntPtr(filters, IntPtr.Size));
                _ = Call("SetFilter", window, _selectedFilter);
                NativeMethods.FreeList(filters);
                _filterSet = true;
                return;
            }

            _ = Call(SetFileNameMethod, window, selected);
            if (!SelectionReady(window))
            {
                return;
            }

            _ = caller.Invoke(() => dialog.Filter = ShortenedNativeFileFilter);
            ChangedWhileOpen = NativeMethods.Visible(window) != 0 && (nint)Call("GetFilter", window)! == _selectedFilter &&
                caller.Invoke(() => dialog.Filter == ShortenedNativeFileFilter);
            _observer = OnResponse;
            _ = NativeMethods.CloseTestConnect(window, "response", Marshal.GetFunctionPointerForDelegate(_observer), 0, 0, 0);
            Submissions++;
            NativeMethods.Respond(window, Accept);
        }

        /// <summary>Retains the native observer until the chooser has been disposed.</summary>
        internal void KeepObserverAlive() => GC.KeepAlive(_observer);

        /// <summary>Checks native selection and acceptance readiness.</summary>
        /// <param name="window">The chooser window.</param>
        /// <returns>Whether the selected file can be submitted.</returns>
        private bool SelectionReady(nint window)
        {
            var button = NativeMethods.ResponseWidget(window, Accept);
            return SelectedNames(window).SequenceEqual([selected], StringComparer.Ordinal) && button != 0 &&
                NativeMethods.InitialHintSensitive(button) != 0 && NativeMethods.InitialHintSensitive(FileChooser(window)) != 0;
        }

        /// <summary>Records each native acceptance response.</summary>
        /// <param name="window">The emitting chooser.</param>
        /// <param name="response">The native response identifier.</param>
        /// <param name="data">The callback data.</param>
        private void OnResponse(nint window, int response, nint data)
        {
            if (response != Accept)
            {
                return;
            }

            Responses++;
        }
    }
}

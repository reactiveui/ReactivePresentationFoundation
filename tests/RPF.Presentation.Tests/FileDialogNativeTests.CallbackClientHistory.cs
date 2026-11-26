// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Matches WPF's explicit-client history after a successful or throwing FolderOk callback.</summary>
    /// <returns>The asynchronous assertions over both fresh client identifiers.</returns>
    [Test]
    public async Task NativeExplicitClientHistoryAfterFolderOkFailure()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_CALLBACK_HISTORY_TESTS") != "1")
        {
            Skip.Test("Requires isolated Linux GTK and native/callback-history test opt-ins.");
            return;
        }

        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(state, Path.GetTempPath()))
        {
            Skip.Test("Requires fresh isolated rpf-dialog-test-* XDG_STATE_HOME.");
            return;
        }

        var completion = new TaskCompletionSource<(CallbackHistoryObservation Control, CallbackHistoryObservation Throwing)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                completion.SetResult(ObserveCallbackClientHistory());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        TraceCallbackClientHistory(actual.Control, throwOnAccept: false);
        TraceCallbackClientHistory(actual.Throwing, throwOnAccept: true);
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.Control.Client).IsNotEqualTo(actual.Throwing.Client);
        await VerifyCallbackClientHistory(actual.Control, throwOnAccept: false);
        await VerifyCallbackClientHistory(actual.Throwing, throwOnAccept: true);
    }

    /// <summary>Uses the same process and fixture root for the control and throwing callback.</summary>
    /// <returns>The two observations with distinct fresh client identifiers.</returns>
    private static (CallbackHistoryObservation Control, CallbackHistoryObservation Throwing) ObserveCallbackClientHistory()
    {
        // Retain the fixture and its isolated client history for diagnostics.
        var root = Directory.CreateTempSubdirectory("rpf-callback-client-history-");
        var first = Directory.CreateDirectory(Path.Combine(root.FullName, "FIRST")).FullName;
        var second = Directory.CreateDirectory(Path.Combine(root.FullName, "SECOND")).FullName;
        return (ObserveCallbackClientHistory(first, second, false), ObserveCallbackClientHistory(first, second, true));
    }

    /// <summary>Accepts SECOND as the current folder and observes the next chooser without navigating it.</summary>
    /// <param name="first">The initial and fallback folder.</param>
    /// <param name="second">The selected current folder.</param>
    /// <param name="throwOnAccept">Whether the acceptance callback throws.</param>
    /// <returns>The public result, rollback and reopened native location.</returns>
    private static CallbackHistoryObservation ObserveCallbackClientHistory(string first, string second, bool throwOnAccept)
    {
        var actual = new CallbackHistoryObservation { Second = second };
        var dialog = new OpenFolderDialog { InitialDirectory = first, ClientGuid = actual.Client, AddToRecent = false };
        actual.BeforeName = dialog.FolderName;
        actual.BeforeNames = dialog.FolderNames;
        dialog.FolderOk += (_, _) =>
        {
            actual.CallbackCount++;
            actual.CallbackFolder = dialog.FolderName;
            if (!throwOnAccept)
            {
                return;
            }

            throw new InvalidOperationException("Intentional explicit-client FolderOk failure.");
        };
        var driver = new CallbackHistoryDriver(first, second);
        try
        {
            actual.FirstResult = Drive(() => dialog.ShowDialog(), driver.Step);
        }
        catch (Exception exception)
        {
            actual.FirstFailure = exception;
        }

        GC.KeepAlive(driver);
        actual.StartedAtFirst = driver.StartedAtFirst;
        actual.ReachedSecond = driver.ReachedSecond;
        actual.Submissions = driver.Submissions;
        actual.AfterName = dialog.FolderName;
        actual.AfterNames = dialog.FolderNames;
        (actual.ReopenResult, actual.ReopenedFolder) = ObserveReopenedClientFolder(first, actual.Client);
        return actual;
    }

    /// <summary>Cancels after observing the actual initial native folder for the same client.</summary>
    /// <param name="first">The fallback that remembered history should override.</param>
    /// <param name="client">The original dialog's fresh explicit identifier.</param>
    /// <returns>The cancellation result and initially visible folder.</returns>
    private static (bool? Result, string? Folder) ObserveReopenedClientFolder(string first, Guid client)
    {
        var dialog = new OpenFolderDialog { DefaultDirectory = first, ClientGuid = client, AddToRecent = false };
        string? folder = null;
        var cancelled = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || cancelled || tick < SelectionTick || !FolderChooserReady(window))
            {
                return;
            }

            folder = CurrentFolder(window);
            cancelled = true;
            NativeMethods.Respond(window, Cancel);
        });
        return (result, folder);
    }

    /// <summary>Separates managed selection rollback from native accepted-directory history.</summary>
    /// <param name="actual">The completed native observations.</param>
    /// <param name="throwOnAccept">Whether selection rollback is expected.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyCallbackClientHistory(CallbackHistoryObservation actual, bool throwOnAccept)
    {
        await Assert.That(actual.FirstFailure).IsNull();
        await Assert.That(actual.FirstResult).IsTrue();
        await Assert.That(actual.BeforeName).IsEmpty();
        await Assert.That(actual.BeforeNames).IsEmpty();
        await Assert.That(actual.StartedAtFirst).IsTrue();
        await Assert.That(actual.ReachedSecond).IsTrue();
        await Assert.That(actual.Submissions).IsEqualTo(1);
        await Assert.That(actual.CallbackCount).IsEqualTo(1);
        await Assert.That(actual.CallbackFolder).IsEqualTo(actual.Second);
        await Assert.That(actual.AfterName).IsEqualTo(throwOnAccept ? actual.BeforeName : actual.Second);
        await Assert.That(actual.AfterNames).IsEquivalentTo(throwOnAccept ? actual.BeforeNames : new[] { actual.Second });
        await Assert.That(actual.ReopenResult).IsFalse();
        await Assert.That(actual.ReopenedFolder).IsEqualTo(actual.Second);
    }

    /// <summary>Records both observations before either case's assertions can fail.</summary>
    /// <param name="actual">The completed native observations.</param>
    /// <param name="throwOnAccept">Whether the callback threw.</param>
    private static void TraceCallbackClientHistory(CallbackHistoryObservation actual, bool throwOnAccept) =>
        LogActiveShutdown($"client-history throw={throwOnAccept} client={actual.Client} firstResult={actual.FirstResult} " +
            $"before={actual.BeforeName} after={actual.AfterName} callbacks={actual.CallbackCount} callbackFolder={actual.CallbackFolder} " +
            $"submissions={actual.Submissions} reopened={actual.ReopenedFolder} reopenResult={actual.ReopenResult} failure={actual.FirstFailure}");

    /// <summary>Enters SECOND before a single native Select-button activation.</summary>
    /// <param name="first">The expected initial folder.</param>
    /// <param name="second">The folder to enter and accept.</param>
    private sealed class CallbackHistoryDriver(string first, string second)
    {
        /// <summary>Whether navigation to SECOND has been requested.</summary>
        private bool _requested;

        /// <summary>Whether SECOND has had a separate GTK turn to settle.</summary>
        private bool _settled;

        /// <summary>Gets whether the first chooser initially displayed FIRST.</summary>
        internal bool StartedAtFirst { get; private set; }

        /// <summary>Gets whether SECOND became the current folder before acceptance.</summary>
        internal bool ReachedSecond { get; private set; }

        /// <summary>Gets the number of explicit Select-button activations.</summary>
        internal int Submissions { get; private set; }

        /// <summary>Navigates once, then accepts only after SECOND is current and the chooser is ready.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether an unexpected message is visible.</param>
        /// <param name="tick">The current automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick || Submissions != 0 || !FolderChooserReady(window))
            {
                return;
            }

            var current = CurrentFolder(window);
            if (!_requested)
            {
                StartedAtFirst = current == first;
                _requested = true;
                _ = Call(nameof(CurrentFolder), window, second);
                return;
            }

            if (current != second)
            {
                return;
            }

            ReachedSecond = true;
            if (!_settled)
            {
                _settled = true;
                return;
            }

            Submissions++;
            ClickFolderSelect(window);
        }
    }

    /// <summary>Retains the first dialog transaction and independently reopened native folder.</summary>
    private sealed class CallbackHistoryObservation
    {
        /// <summary>Gets the identifier shared by exactly this pair of choosers.</summary>
        internal Guid Client { get; } = Guid.NewGuid();

        /// <summary>Gets or initializes the expected selected and remembered folder.</summary>
        internal string Second { get; init; } = string.Empty;

        /// <summary>Gets or sets the initial managed folder name.</summary>
        internal string BeforeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the initial managed selections.</summary>
        internal string[] BeforeNames { get; set; } = [];

        /// <summary>Gets or sets the first public ShowDialog result.</summary>
        internal bool? FirstResult { get; set; }

        /// <summary>Gets or sets an unexpectedly propagated first-dialog failure.</summary>
        internal Exception? FirstFailure { get; set; }

        /// <summary>Gets or sets the number of FolderOk callbacks.</summary>
        internal int CallbackCount { get; set; }

        /// <summary>Gets or sets the tentative selection observed inside FolderOk.</summary>
        internal string? CallbackFolder { get; set; }

        /// <summary>Gets or sets the committed or restored managed folder name.</summary>
        internal string AfterName { get; set; } = string.Empty;

        /// <summary>Gets or sets the committed or restored managed selections.</summary>
        internal string[] AfterNames { get; set; } = [];

        /// <summary>Gets or sets whether the first chooser displayed FIRST.</summary>
        internal bool StartedAtFirst { get; set; }

        /// <summary>Gets or sets whether navigation reached SECOND.</summary>
        internal bool ReachedSecond { get; set; }

        /// <summary>Gets or sets the number of submitted Select actions.</summary>
        internal int Submissions { get; set; }

        /// <summary>Gets or sets the second chooser's cancellation result.</summary>
        internal bool? ReopenResult { get; set; }

        /// <summary>Gets or sets its initial visible native folder.</summary>
        internal string? ReopenedFolder { get; set; }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The number of submissions when the first acceptance is vetoed.</summary>
    private const int VetoSubmissionCount = 2;

    /// <summary>Checks RPF liveness after shutdown; WPF acceptance parity remains unverified.</summary>
    /// <param name="openBeforeShutdown">Whether shutdown occurs with the chooser already visible.</param>
    /// <param name="vetoFirst">Whether the first selection is vetoed before accepting a retry.</param>
    /// <returns>The bounded native assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task NativeOwnerlessFolderAcceptanceAfterFinishedShutdownRpfLiveness(bool openBeforeShutdown, bool vetoFirst)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_POSTSHUTDOWN_ACCEPTANCE_TESTS") != "1")
        {
            Skip.Test("Requires isolated Linux GTK and RPF_FILE_DIALOG_NATIVE_TESTS=1, RPF_POSTSHUTDOWN_ACCEPTANCE_TESTS=1.");
            return;
        }

        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(state, Path.GetTempPath()))
        {
            Skip.Test("Requires a fresh isolated rpf-dialog-test-* XDG_STATE_HOME under the temporary directory.");
            return;
        }

        var completion = new TaskCompletionSource<Func<Task>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                completion.SetResult(ExercisePostShutdownFolderAcceptance(openBeforeShutdown, vetoFirst));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var verify = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await verify();
    }

    /// <summary>Runs public ownerless acceptance with automation independent of the stopped dispatcher.</summary>
    /// <param name="openBeforeShutdown">Whether to shut down after observing the chooser.</param>
    /// <param name="vetoFirst">Whether to veto and then retry acceptance.</param>
    /// <returns>Assertions over observations captured after all native work has stopped.</returns>
    private static Func<Task> ExercisePostShutdownFolderAcceptance(bool openBeforeShutdown, bool vetoFirst)
    {
        var scenario = new PostShutdownAcceptanceScenario(openBeforeShutdown, vetoFirst);
        return scenario.Run();
    }

    /// <summary>Owns the observations shared by the caller and native automation.</summary>
    private sealed class PostShutdownAcceptanceScenario
    {
        /// <summary>Whether the chooser opens before shutdown.</summary>
        private readonly bool _openBeforeShutdown;

        /// <summary>Whether the first acceptance is vetoed.</summary>
        private readonly bool _vetoFirst;

        /// <summary>The selected folder.</summary>
        private readonly string _selected;

        /// <summary>The previous folder.</summary>
        private readonly string _previous;

        /// <summary>The caller dispatcher.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The caller thread identifier.</summary>
        private readonly int _callerId;

        /// <summary>The recent-folder client identifier.</summary>
        private readonly Guid _client;

        /// <summary>The chooser under test.</summary>
        private readonly OpenFolderDialog _dialog;

        /// <summary>The observed acceptance callbacks.</summary>
        private int _callbacks;

        /// <summary>The submitted acceptances.</summary>
        private int _submitted;

        /// <summary>The observed native responses.</summary>
        private int _signals;

        /// <summary>The observed shutdown completions.</summary>
        private int _finished;

        /// <summary>Whether shutdown was requested.</summary>
        private bool _requested;

        /// <summary>Whether a chooser was observed.</summary>
        private bool _seen;

        /// <summary>Whether callbacks ran on the expected thread after shutdown.</summary>
        private bool _callbackCorrect = true;

        /// <summary>Whether tentative folder values were correct.</summary>
        private bool _tentativeCorrect = true;

        /// <summary>Whether the previous folder was retained after the veto.</summary>
        private bool _historyBeforeRetry = true;

        /// <summary>Whether the response callback was connected.</summary>
        private bool _connected;

        /// <summary>The captured automation exception.</summary>
        private Exception? _automationFailure;

        /// <summary>Initializes a new instance of the <see cref="PostShutdownAcceptanceScenario"/> class.</summary>
        /// <param name="openBeforeShutdown">Whether the chooser opens before shutdown.</param>
        /// <param name="vetoFirst">Whether the first acceptance is vetoed.</param>
        public PostShutdownAcceptanceScenario(bool openBeforeShutdown, bool vetoFirst)
        {
            // Retain the fixture as diagnostic evidence, including on bounded failure.
            var root = Directory.CreateTempSubdirectory("rpf-postshutdown-accept-").FullName;
            _openBeforeShutdown = openBeforeShutdown;
            _vetoFirst = vetoFirst;
            _selected = Directory.CreateDirectory(Path.Combine(root, "selected")).FullName;
            _previous = Directory.CreateDirectory(Path.Combine(root, "previous")).FullName;
            _dispatcher = Dispatcher.CurrentDispatcher;
            _callerId = Environment.CurrentManagedThreadId;
            _client = Guid.NewGuid();
            _dialog = new OpenFolderDialog { InitialDirectory = root, FolderName = _previous, ClientGuid = _client, AddToRecent = false };
            _dispatcher.ShutdownFinished += (_, _) => Interlocked.Increment(ref _finished);
            _dialog.FolderOk += (_, args) =>
            {
                _callbackCorrect &= Environment.CurrentManagedThreadId == _callerId && _dispatcher.HasShutdownStarted && _dispatcher.HasShutdownFinished;
                _tentativeCorrect &= _dialog.FolderName == _selected && _dialog.FolderNames.SequenceEqual([_selected]);

                args.Cancel = _vetoFirst && Volatile.Read(ref _callbacks) == 0;
                _ = Interlocked.Increment(ref _callbacks);
            };
        }

        /// <summary>Runs the chooser and returns assertions for the captured observations.</summary>
        /// <returns>The asynchronous assertions.</returns>
        public Func<Task> Run()
        {
            if (!_openBeforeShutdown)
            {
                _dispatcher.InvokeShutdown();
            }

            VetoResponseHandler response = (_, value, _) =>
            {
                if (value != Accept)
                {
                    return;
                }

                _ = Interlocked.Increment(ref _signals);
            };
            using var stopped = new ManualResetEventSlim();
            var driver = new NativeDriveState(
                (window, message, tick) => Tick(window, message, tick, response),
                MaximumTicks,
                nameof(NativeOwnerlessFolderAcceptanceAfterFinishedShutdownRpfLiveness));
            var automation = new Thread(() =>
            {
                try
                {
                    while (!stopped.Wait(TickMilliseconds))
                    {
                        driver.Tick();
                    }
                }
                catch (Exception exception)
                {
                    _automationFailure = exception;
                }
            }) { IsBackground = true };
            automation.Start();
            bool? result;
            bool automationStopped;
            try
            {
                result = _dialog.ShowDialog();
            }
            finally
            {
                stopped.Set();
                automationStopped = automation.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds));

                GC.KeepAlive(response);
            }

            if (!automationStopped)
            {
                throw new TimeoutException("Post-shutdown acceptance automation did not terminate.");
            }

            return () => Verify(result);
        }

        /// <summary>Drives one automation tick against the native chooser.</summary>
        /// <param name="window">The native chooser.</param>
        /// <param name="message">Whether an unexpected message is visible.</param>
        /// <param name="tick">The current automation tick.</param>
        /// <param name="response">The response callback retained for the dialog lifetime.</param>
        private void Tick(nint window, bool message, int tick, VetoResponseHandler response)
        {
            _seen = true;
            if (message || tick >= MaximumTicks - 1)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (_openBeforeShutdown && !_requested)
            {
                _requested = true;
                _ = _dispatcher.BeginInvoke(() => _dispatcher.InvokeShutdown());
                return;
            }

            if (!CanSubmit(tick))
            {
                return;
            }

            _ = Call("SetFileName", window, _selected);
            if (!SelectedNames(window).SequenceEqual([_selected], StringComparer.Ordinal))
            {
                return;
            }

            if (!_connected)
            {
                _connected = true;
                _ = NativeMethods.CloseTestConnect(window, "response", Marshal.GetFunctionPointerForDelegate(response), 0, 0, 0);
            }

            if (_submitted == 1)
            {
                _historyBeforeRetry = _dialog.FolderName == _previous;
            }

            _submitted++;
            NativeMethods.Respond(window, Accept);
        }

        /// <summary>Checks whether shutdown and any previous callback have completed before submission.</summary>
        /// <param name="tick">The current automation tick.</param>
        /// <returns>Whether another native acceptance may be submitted.</returns>
        private bool CanSubmit(int tick) =>
            _dispatcher.HasShutdownFinished && tick >= SelectionTick &&
            _submitted < (_vetoFirst ? VetoSubmissionCount : 1) &&
            (_submitted != 1 || Volatile.Read(ref _callbacks) != 0);

        /// <summary>Checks observations after native automation has stopped.</summary>
        /// <param name="result">The chooser result.</param>
        /// <returns>The asynchronous assertions.</returns>
        private async Task Verify(bool? result)
        {
            await Assert.That(_automationFailure).IsNull();
            await Assert.That(_seen).IsTrue();
            await Assert.That(Volatile.Read(ref _finished)).IsEqualTo(1);
            await Assert.That(result).IsTrue();
            await Assert.That(_submitted).IsEqualTo(_vetoFirst ? VetoSubmissionCount : 1);
            await Assert.That(Volatile.Read(ref _signals)).IsEqualTo(_vetoFirst ? VetoSubmissionCount : 1);
            await Assert.That(Volatile.Read(ref _callbacks)).IsEqualTo(_vetoFirst ? VetoSubmissionCount : 1);
            await Assert.That(_callbackCorrect).IsTrue();
            await Assert.That(_tentativeCorrect).IsTrue();
            await Assert.That(_historyBeforeRetry).IsTrue();
            await Assert.That(_dialog.FolderName).IsEqualTo(_selected);
            await Assert.That(_dialog.FolderNames.SequenceEqual([_selected])).IsTrue();
            await Assert.That(RememberedFolder(_client)).IsEqualTo(_selected);
        }
    }
}

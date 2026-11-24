// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Records native Shell acceptance behavior while a cancelled callback pumps messages.</summary>
/// <remarks>
/// Opt in with RPF_FILE_REENTRANT_ORACLE=1 (environment or test parameter).
/// The console prints a unique title, an existing Target.txt file and a marker directory. Select that file,
/// click Open, and wait for the first-callback-ready file. Within twenty seconds,
/// click Open again, then create second-select-attempted in that directory.
/// This marker attests the external input attempt, independently of whether Shell raises
/// another FileOk. Wait for first-callback-complete before clicking Cancel or closing.
/// The event trace records whether FileOk runs inside the first callback. Both callbacks
/// are vetoed, so the dialog remains open until the driver cancels it.
/// With RPF_FILE_REENTRANT_INNER_ACCEPT=1, only the nested second callback accepts.
/// Final results and file names are logged for comparison with genuine WPF, without assumptions.
/// After first-callback-complete, cancel only if the chooser remains open.
/// </remarks>
[NotInParallel]
public sealed class OpenFileReentrantOracleTests
{
    /// <summary>The CompletionSeconds bound.</summary>
    private const int CompletionSeconds = 75;

    /// <summary>The JoinSeconds bound.</summary>
    private const int JoinSeconds = 5;

    /// <summary>The PumpSeconds bound.</summary>
    private const int PumpSeconds = 20;

    /// <summary>The PollMilliseconds bound.</summary>
    private const int PollMilliseconds = 50;

    /// <summary>Observes externally driven acceptance inside a message-pumping callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserveAcceptanceDuringCancelledCallback()
    {
        const int expectedCallbacks = 2;
        if (!OperatingSystem.IsWindows() ||
            (Environment.GetEnvironmentVariable("RPF_FILE_REENTRANT_ORACLE") != "1" &&
             !Environment.GetCommandLineArgs().Contains("RPF_FILE_REENTRANT_ORACLE=1", StringComparer.Ordinal)))
        {
            Skip.Test("Requires interactive Windows and RPF_FILE_REENTRANT_ORACLE=1.");
            return;
        }

        var innerAccept = Environment.GetEnvironmentVariable("RPF_FILE_REENTRANT_INNER_ACCEPT") == "1" ||
            Environment.GetCommandLineArgs().Contains("RPF_FILE_REENTRANT_INNER_ACCEPT=1", StringComparer.Ordinal);
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"RPF-file-reentrant-{Guid.NewGuid():N}")).FullName;
        var target = Path.Combine(root, "Target.txt");
        var original = Path.Combine(root, "Original.txt");
        await File.WriteAllTextAsync(target, "Existing file for the native FileOk reentrancy oracle.");
        await File.WriteAllTextAsync(original, "Original selection for the native FileOk reentrancy oracle.");
        var title = $"RPF file reentrant oracle {Path.GetFileName(root)}";
        await TestContext.Current!.OutputWriter.WriteLineAsync($"REENTRANT ORACLE title={title}; target={target}; markers={root}; innerAccept={innerAccept}");
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() => Observe(root, original, title, innerAccept, completion)) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            caller.SetApartmentState(ApartmentState.STA);
        }

        caller.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
        await Task.Run(() => caller.Join(TimeSpan.FromSeconds(JoinSeconds)));
        await TestContext.Current!.OutputWriter.WriteLineAsync($"REENTRANT OBSERVATION result={observed.Result}; callbacks={observed.Callbacks}; nested={observed.Nested}; name={observed.Name};" +
            $" events={string.Join(';', observed.Events)}");
        await Assert.That(caller.IsAlive).IsFalse();
        await Assert.That(observed.FirstCallback).IsTrue();
        await Assert.That(observed.ExternalAttempt).IsTrue();
        await Assert.That(observed.Callbacks).IsEqualTo(expectedCallbacks);
        await Assert.That(observed.Nested).IsEqualTo(1);
        if (innerAccept)
        {
            await Assert.That(observed.Result).IsTrue();
            await Assert.That(observed.Name).IsEqualTo(original);
            return;
        }

        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Runs the chooser and bounded nested dispatcher on an STA thread.</summary>
    /// <param name="root">The external driver marker directory.</param>
    /// <param name="target">The original file name before user selection.</param>
    /// <param name="title">The unique native chooser title.</param>
    /// <param name="innerAccept">Whether the nested second callback accepts.</param>
    /// <param name="completion">Receives immutable observations.</param>
    private static void Observe(string root, string target, string title, bool innerAccept, TaskCompletionSource<Observation> completion)
    {
        const int secondCallback = 2;
        var dispatcher = Dispatcher.CurrentDispatcher;
        try
        {
            var dialog = new OpenFileDialog { Title = title, InitialDirectory = root, FileName = target, AddToRecent = false };
            var events = new List<string>();
            var callbacks = 0;
            var nested = 0;
            var insideFirst = false;
            var externalAttempt = false;
            dialog.FileOk += (_, args) =>
            {
                var callback = ++callbacks;
                events.Add($"enter:{callback}:insideFirst={insideFirst}:cancel={args.Cancel}:name={dialog.FileName}");
                args.Cancel = !(innerAccept && insideFirst && callback == secondCallback);
                if (insideFirst)
                {
                    nested++;
                }
                else if (callbacks == 1)
                {
                    insideFirst = true;
                    File.WriteAllText(Path.Combine(root, "first-callback-ready"), title);
                    externalAttempt = Pump(root);
                    insideFirst = false;
                    File.WriteAllText(Path.Combine(root, "first-callback-complete"), string.Join(';', events));
                }

                events.Add($"exit:{callback}:cancel={args.Cancel}:name={dialog.FileName}");
            };
            var result = dialog.ShowDialog();
            events.Add($"show-return:result={result}:name={dialog.FileName}");
            File.WriteAllText(Path.Combine(root, "show-return"), string.Join(';', events));
            _ = completion.TrySetResult(new(result, callbacks, nested, dialog.FileName, events.ToArray(), callbacks > 0, externalAttempt));
        }
        catch (Exception exception)
        {
            _ = completion.TrySetException(exception);
        }
        finally
        {
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>Pumps native messages for a bounded external input window.</summary>
    /// <param name="root">The marker directory.</param>
    /// <returns>Whether the driver attested its second input while the callback ran.</returns>
    private static bool Pump(string root)
    {
        var frame = new DispatcherFrame();
        var started = Stopwatch.GetTimestamp();
        var externalAttempt = false;
        var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PollMilliseconds) };
        poll.Tick += (_, _) =>
        {
            externalAttempt |= File.Exists(Path.Combine(root, "second-select-attempted"));
            frame.Continue = Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(PumpSeconds);
        };
        poll.Start();
        try
        {
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            poll.Stop();
        }

        return externalAttempt;
    }

    /// <summary>Captures observations without assuming native reentrancy behavior.</summary>
    /// <param name="Result">Native result.</param>
    /// <param name="Callbacks">Total callback count.</param>
    /// <param name="Nested">Nested callback count.</param>
    /// <param name="Name">Final selected name.</param>
    /// <param name="Events">Entry and exit ordering.</param>
    /// <param name="FirstCallback">Whether the first callback occurred.</param>
    /// <param name="ExternalAttempt">Whether external input was attested during the callback.</param>
    private sealed record Observation(bool? Result, int Callbacks, int Nested, string Name, string[] Events, bool FirstCallback, bool ExternalAttempt);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises GTK file chooser lifetime when its owner closes during acceptance.</summary>
public sealed partial class WaylandActiveDialogOwnerTests
{
    /// <summary>Closing the owner in FileOk dismisses the chooser with or without a veto.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingOwnerInFileOkDismissesChooser()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_FILE_OWNER_CLOSE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_FILE_OWNER_CLOSE_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var results = await Task.Run(RunFileOwnerCloseScenarios).WaitAsync(TimeSpan.FromSeconds(OwnerCloseWatchdogSeconds));
        foreach (var result in results)
        {
            await Assert.That(result.Result).IsFalse();
            await Assert.That(result.ChooserFound).IsTrue();
            await Assert.That(result.OwnerClosed).IsTrue();
            await Assert.That(result.OwnerHostReleased).IsTrue();
            await Assert.That(result.ChooserReleased).IsTrue();
            await Assert.That(result.WatchdogTriggered).IsFalse();
            await Assert.That(result.CloseToReturnMilliseconds).IsLessThan(TimeoutMilliseconds);
            await Assert.That(result.Callbacks).IsEqualTo(1);
            await Assert.That(result.CallbackFileName).IsEqualTo(result.AcceptedFileName);
        }

        await Assert.That(results[0].FileName).IsEqualTo(results[0].PreviousFileName);
        await Assert.That(results[1].FileName).IsEqualTo(results[1].AcceptedFileName);
    }

    /// <summary>Runs the scenarios on the GTK and dispatcher owner thread.</summary>
    /// <returns>The observed results.</returns>
    private static FileOwnerCloseResult[] RunFileOwnerCloseScenarios()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-file-owner-close-{Guid.NewGuid():N}");
        var previous = Path.Combine(directory, "previous.txt");
        var selected = Path.Combine(directory, "accepted.txt");
        _ = Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(previous, "previous");
            File.WriteAllText(selected, "accepted");
            using var backend = new WaylandNativeWindowBackend();
            PlatformWpfBootstrap.Initialize(backend);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            return [RunFileOwnerCloseScenario(true, previous, selected), RunFileOwnerCloseScenario(false, previous, selected)];
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            File.Delete(previous);
            File.Delete(selected);
            Directory.Delete(directory);
        }
    }

    /// <summary>Closes the owner from the file acceptance callback.</summary>
    /// <param name="vetoAcceptance">Whether to cancel the tentative selection.</param>
    /// <param name="previous">The original selection.</param>
    /// <param name="selected">The file to select in GTK.</param>
    /// <returns>The observed lifecycle and selection state.</returns>
    private static FileOwnerCloseResult RunFileOwnerCloseScenario(bool vetoAcceptance, string previous, string selected)
    {
        var owner = new Window { Title = "RPF Wayland file dialog owner close test" };
        var chooserFound = false;
        var ownerClosed = false;
        var watchdog = false;
        var callbacks = 0;
        var callbackName = string.Empty;
        var ticks = 0;
        var closeWatch = new Stopwatch();
        var start = Stopwatch.GetTimestamp();
        owner.Closed += (_, _) => ownerClosed = true;
        var dialog = new OpenFileDialog { Title = DialogTitle, FileName = previous, InitialDirectory = Path.GetDirectoryName(previous)!, AddToRecent = false };
        dialog.FileOk += (_, args) =>
        {
            callbacks++;
            callbackName = dialog.FileName;
            args.Cancel = vetoAcceptance;
            closeWatch.Restart();
            owner.Close();
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            var chooser = FindChooser();
            if (chooser == 0)
            {
                if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= TimeoutMilliseconds)
                {
                    throw new TimeoutException("The GTK file chooser did not appear on the isolated Wayland display.");
                }

                return;
            }

            chooserFound = true;
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= TimeoutMilliseconds)
            {
                watchdog = true;
                NativeMethods.Respond(chooser, Cancel);
            }
            else if (!closeWatch.IsRunning && ticks >= OwnerCloseSelectionTick && NativeMethods.SetFilename(chooser, selected) != 0)
            {
                NativeMethods.Respond(chooser, OwnerCloseAccept);
            }
        };
        try
        {
            owner.Show();
            timer.Start();
            var result = dialog.ShowDialog(owner);
            var elapsed = closeWatch.IsRunning ? closeWatch.Elapsed.TotalMilliseconds : double.MaxValue;
            return new(result, chooserFound, ownerClosed, owner.NativeHost is null, FindAnyChooser() == 0, watchdog, elapsed, callbacks, callbackName, dialog.FileName, previous, selected);
        }
        finally
        {
            timer.Stop();
            owner.Close();
        }
    }

    /// <summary>The state observed after the file chooser returns.</summary>
    /// <param name="Result">The dialog result.</param>
    /// <param name="ChooserFound">Whether the chooser appeared.</param>
    /// <param name="OwnerClosed">Whether the owner raised Closed.</param>
    /// <param name="OwnerHostReleased">Whether the owner released its native host.</param>
    /// <param name="ChooserReleased">Whether GTK released the chooser.</param>
    /// <param name="WatchdogTriggered">Whether fallback cancellation was required.</param>
    /// <param name="CloseToReturnMilliseconds">The delay between closing and returning.</param>
    /// <param name="Callbacks">The number of acceptance callbacks.</param>
    /// <param name="CallbackFileName">The tentative filename observed in FileOk.</param>
    /// <param name="FileName">The stored filename after the dialog returns.</param>
    /// <param name="PreviousFileName">The original filename.</param>
    /// <param name="AcceptedFileName">The filename selected in GTK.</param>
    private sealed record FileOwnerCloseResult(
        bool? Result,
        bool ChooserFound,
        bool OwnerClosed,
        bool OwnerHostReleased,
        bool ChooserReleased,
        bool WatchdogTriggered,
        double CloseToReturnMilliseconds,
        int Callbacks,
        string CallbackFileName,
        string FileName,
        string PreviousFileName,
        string AcceptedFileName);
}

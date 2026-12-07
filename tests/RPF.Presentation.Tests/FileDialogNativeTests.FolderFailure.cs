// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks callback exception handling, selection rollback and chooser recovery.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFocusedFolderFailure()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-failure-");
        try
        {
            var previous = Directory.CreateDirectory(Path.Combine(root.FullName, "previous")).FullName;
            var selected = Directory.CreateDirectory(Path.Combine(root.FullName, "selected")).FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, FolderName = previous, AddToRecent = false };
            var expected = new IOException("folder callback failure");
            var count = 0;
            string? observed = null;
            dialog.FolderOk += (_, _) =>
            {
                count++;
                observed = dialog.FolderName;
                throw expected;
            };

            var driver = new FolderAcceptanceDriver(selected, Environment.GetEnvironmentVariable("RPF_FOLDER_FAILURE_REPEAT_ACCEPT") == "1");
            var result = Drive(() => dialog.ShowDialog(), driver.Step);
            GC.KeepAlive(driver);
            LogActiveShutdown($"folder-failure repeat={driver.Repeats} submissions={driver.Submissions} responses={driver.Responses} callbacks={count}");

            var retry = Drive(
                () => new OpenFolderDialog { InitialDirectory = root.FullName, AddToRecent = false }.ShowDialog(),
                static (window, _, _) => NativeMethods.Respond(window, Cancel));
            var pumpFailure = RunOnGtkWorker(() => ExerciseHandledDispatcherFailure(root.FullName));
            await Assert.That(result).IsTrue();
            await Assert.That(count).IsEqualTo(1);
            await Assert.That(driver.Submissions).IsEqualTo(1);
            await Assert.That(driver.Responses).IsEqualTo(1);
            await Assert.That(observed).IsEqualTo(selected);
            await Assert.That(dialog.FolderName).IsEqualTo(previous);
            await Assert.That(dialog.FolderNames).IsEquivalentTo(new[] { previous });
            await Assert.That(retry).IsFalse();
            await Assert.That(pumpFailure.Injected).IsTrue();
            await Assert.That(pumpFailure.Propagated).IsTrue();
            await Assert.That(pumpFailure.UnhandledCount).IsEqualTo(0);
            await Assert.That(pumpFailure.OtherCount).IsEqualTo(1);
            await Assert.That(pumpFailure.Retry).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs direct backend operations on the process-wide GTK owner thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>The operation result.</returns>
    private static T RunOnGtkWorker<T>(Func<T> action)
    {
        var worker = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkSharedDispatcher", throwOnError: true)!;
        foreach (var method in worker.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (method.Name == "Invoke" && method.GetParameters()[0].ParameterType.GetGenericArguments().Length == 1)
            {
                try
                {
                    return (T)method.MakeGenericMethod(typeof(T)).Invoke(null, [action])!;
                }
                catch (TargetInvocationException exception) when (exception.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                    throw;
                }
            }
        }

        throw new MissingMethodException(worker.FullName, "Invoke");
    }

    /// <summary>Injects a captured native callback failure while dispatcher exceptions are marked handled.</summary>
    /// <param name="root">The isolated folder.</param>
    /// <returns>The callback, dispatcher and subsequent chooser observations.</returns>
    private static (bool Injected, bool Propagated, int UnhandledCount, int OtherCount, bool? Retry) ExerciseHandledDispatcherFailure(string root)
    {
        const int CancelTick = 8;
        const int FailureIntervalMilliseconds = 50;
        var expected = new IOException("captured GTK callback failure");
        var other = new InvalidOperationException("unrelated dispatcher timer failure");
        var dispatcher = Dispatcher.CurrentDispatcher;
        var failures = new HandledDispatcherFailures(expected, other);
        var injected = false;
        var failingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(FailureIntervalMilliseconds) };
        failingTimer.Tick += (_, _) =>
        {
            failingTimer.Stop();
            throw other;
        };
        Exception? failure = null;
        dispatcher.UnhandledException += failures.Handle;
        try
        {
            using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = root, AddToRecent = false });
            var entry = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var captured = entry.GetType().GetField("_failure", BindingFlags.Instance | BindingFlags.NonPublic)!;
            try
            {
                failingTimer.Start();
                _ = Drive(() => InvokeBackend(backend, "Show"), (window, _, tick) =>
                {
                    if (failures.OtherCount == 0)
                    {
                        return;
                    }

                    if (!injected)
                    {
                        captured.SetValue(entry, ExceptionDispatchInfo.Capture(expected));
                        injected = true;
                    }
                    else if (tick >= CancelTick)
                    {
                        NativeMethods.Respond(window, Cancel);
                    }
                });
            }
            catch (IOException exception)
            {
                failure = exception;
            }
        }
        finally
        {
            failingTimer.Stop();
            dispatcher.UnhandledException -= failures.Handle;
        }

        var retry = Drive(
            () => new OpenFolderDialog { InitialDirectory = root, AddToRecent = false }.ShowDialog(),
            static (window, _, _) => NativeMethods.Respond(window, Cancel));
        return (injected, ReferenceEquals(failure, expected), failures.CallbackCount, failures.OtherCount, retry);
    }

    /// <summary>Handles only the expected test exceptions on the dispatcher.</summary>
    /// <param name="callback">The injected native callback failure.</param>
    /// <param name="other">The unrelated timer failure.</param>
    private sealed class HandledDispatcherFailures(Exception callback, Exception other)
    {
        /// <summary>Gets the number of callback failures routed as unhandled.</summary>
        internal int CallbackCount { get; private set; }

        /// <summary>Gets the number of unrelated timer failures routed as unhandled.</summary>
        internal int OtherCount { get; private set; }

        /// <summary>Handles either expected failure without swallowing other exceptions.</summary>
        /// <param name="sender">The dispatcher.</param>
        /// <param name="args">The dispatcher exception.</param>
        internal void Handle(object sender, DispatcherUnhandledExceptionEventArgs args)
        {
            if (ReferenceEquals(args.Exception, callback))
            {
                CallbackCount++;
                args.Handled = true;
            }
            else if (ReferenceEquals(args.Exception, other))
            {
                OtherCount++;
                args.Handled = true;
            }
        }
    }
}

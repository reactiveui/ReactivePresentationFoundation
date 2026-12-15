// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the real Windows shell folder picker through its public managed contract.</summary>
/// <remarks>
/// Set RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS=1 on an interactive Windows desktop.
/// Drive the titled chooser windows with CodexComputerRun: select "one 日本語 100%" for
/// accept and retry, select both child folders for multiselect, cancel the cancel window,
/// and select "two folders" once before cancelling the veto window. Select "two folders"
/// in the exception window; the callback must close that window itself.
/// No native dialog or selection callback is replaced by a test double.
/// </remarks>
[NotInParallel]
public sealed partial class OpenFolderDialogWindowsNativeTests
{
    /// <summary>The first child folder, including Unicode and literal percent characters.</summary>
    private const string FirstName = "one 日本語 100%";

    /// <summary>The second child folder.</summary>
    private const string SecondName = "two folders";

    /// <summary>The environment variable that permits desktop interaction.</summary>
    private const string NativeTestVariable = "RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS";

    /// <summary>The diagnostic for hosts without explicit native interaction opt-in.</summary>
    private const string SkipReason = "Requires an interactive Windows desktop and RPF_WINDOWS_FOLDER_DIALOG_NATIVE_TESTS=1.";

    /// <summary>Single and multiple native selections reach FolderOk and return defensive result arrays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeAcceptanceReturnsSelectedFolders()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var first = Path.Combine(root.FullName, FirstName);
            var second = Path.Combine(root.FullName, SecondName);
            var single = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "accept");
                string? observed = null;
                dialog.FolderOk += (_, _) => observed = dialog.FolderName;
                var result = dialog.ShowDialog();
                return (Result: result, Dialog: dialog, Observed: observed);
            });
            await Assert.That(single.Result).IsTrue();
            await Assert.That(single.Dialog.FolderName).IsEqualTo(first);
            await Assert.That(single.Dialog.SafeFolderName).IsEqualTo(FirstName);
            await Assert.That(single.Observed).IsEqualTo(first);
            var names = single.Dialog.FolderNames;
            names[0] = "changed copy";
            await Assert.That(single.Dialog.FolderName).IsEqualTo(first);

            var multiple = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "multiselect");
                dialog.Multiselect = true;
                string[]? observed = null;
                dialog.FolderOk += (_, _) => observed = dialog.FolderNames;
                var result = dialog.ShowDialog();
                return (Result: result, Dialog: dialog, Observed: observed);
            });
            await Assert.That(multiple.Result).IsTrue();
            await Assert.That(multiple.Dialog.FolderNames.Order(StringComparer.Ordinal).SequenceEqual(new[] { first, second }.Order(StringComparer.Ordinal))).IsTrue();
            await Assert.That(multiple.Observed!.SequenceEqual(multiple.Dialog.FolderNames)).IsTrue();
            await Assert.That(multiple.Dialog.SafeFolderNames.Order(StringComparer.Ordinal).SequenceEqual(new[] { FirstName, SecondName }.Order(StringComparer.Ordinal))).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation and a native FolderOk veto restore the previous selection; a nested ShowDialog opens a second native chooser exactly as WPF does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeCancellationAndVetoRestorePreviousSelection()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var previous = Path.Combine(root.FullName, FirstName);
            var candidate = Path.Combine(root.FullName, SecondName);
            var cancelled = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "cancel");
                dialog.FolderName = previous;
                var events = 0;
                dialog.FolderOk += (_, _) => events++;
                var result = dialog.ShowDialog();
                return (Result: result, Name: dialog.FolderName, Events: events);
            });
            await Assert.That(cancelled.Result).IsFalse();
            await Assert.That(cancelled.Name).IsEqualTo(previous);
            await Assert.That(cancelled.Events).IsEqualTo(0);

            var vetoed = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "veto then cancel");
                dialog.FolderName = previous;
                var events = 0;
                string? observed = null;
                InvalidOperationException? reentrant = null;
                dialog.FolderOk += (_, args) =>
                {
                    events++;
                    observed = dialog.FolderName;
                    args.Cancel = true;
                    try
                    {
                        _ = dialog.ShowDialog();
                    }
                    catch (InvalidOperationException error)
                    {
                        reentrant = error;
                    }
                };
                var result = dialog.ShowDialog();
                return (Result: result, Name: dialog.FolderName, Events: events, Observed: observed, Reentrant: reentrant);
            });
            await Assert.That(vetoed.Result).IsFalse();
            await Assert.That(vetoed.Name).IsEqualTo(previous);
            await Assert.That(vetoed.Events).IsEqualTo(1);
            await Assert.That(vetoed.Observed).IsEqualTo(candidate);

            // Native WPF (10.0, Windows 11 26300) opens a second chooser here instead of throwing; the operator cancels it.
            await Assert.That(vetoed.Reentrant).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A throwing native callback completes the chooser, restores the old selection and permits a later presentation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeCallbackExceptionRestoresStateAndAllowsRetry()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var previous = Path.Combine(root.FullName, FirstName);
            var candidate = Path.Combine(root.FullName, SecondName);
            var observation = await OnOwnerThread(() =>
            {
                var dialog = CreateDialog(root.FullName, "exception");
                dialog.FolderName = previous;
                var expected = new IOException("Native FolderOk failure");
                string? observed = null;
                CancelEventHandler throwing = (_, _) =>
                {
                    observed = dialog.FolderName;
                    throw expected;
                };
                dialog.FolderOk += throwing;
                var result = dialog.ShowDialog();

                var restored = dialog.FolderName;
                dialog.FolderOk -= throwing;
                dialog.Title = "RPF native folder - retry";
                var retry = dialog.ShowDialog();
                return (Result: result, Observed: observed, Restored: restored, Retry: retry, Selected: dialog.FolderName);
            });
            await Assert.That(observation.Result).IsTrue();
            await Assert.That(observation.Observed).IsEqualTo(candidate);
            await Assert.That(observation.Restored).IsEqualTo(previous);
            await Assert.That(observation.Retry).IsTrue();
            await Assert.That(observation.Selected).IsEqualTo(previous);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the explicit interactive-test opt-in.</summary>
    /// <returns>Whether native desktop interaction is enabled.</returns>
    private static bool Enabled() => OperatingSystem.IsWindows() &&
        (Environment.GetEnvironmentVariable(NativeTestVariable) == "1" ||
         Environment.GetCommandLineArgs().Contains($"{NativeTestVariable}=1", StringComparer.Ordinal));

    /// <summary>Creates two empty folders owned exclusively by this test.</summary>
    /// <returns>The owned parent directory.</returns>
    private static DirectoryInfo CreateFolders()
    {
        var root = Directory.CreateTempSubdirectory("rpf-windows-native-folder-");
        _ = root.CreateSubdirectory(FirstName);
        _ = root.CreateSubdirectory(SecondName);
        return root;
    }

    /// <summary>Configures a real picker without adding test paths to the recent-items list.</summary>
    /// <param name="root">The owned parent directory.</param>
    /// <param name="stage">The interaction stage shown in the native title.</param>
    /// <returns>The configured public dialog.</returns>
    private static OpenFolderDialog CreateDialog(string root, string stage) => new()
    {
        InitialDirectory = root,
        AddToRecent = false,
        Title = $"RPF native folder - {stage}",
    };

    /// <summary>Constructs and presents a dialog on a dedicated native STA owner thread.</summary>
    /// <typeparam name="T">The observation returned after native cleanup.</typeparam>
    /// <param name="action">The synchronous modal scenario.</param>
    /// <returns>The completed scenario observation.</returns>
    private static Task<T> OnOwnerThread<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}

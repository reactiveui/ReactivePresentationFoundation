// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Edits the folder-name entry through an independent accessibility client.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyAccessibleFolderNameEdit()
    {
        const string AccessibleChildName = "a 日本語 100%";
        var clientPath = Environment.GetEnvironmentVariable("RPF_FOLDER_ENTRY_ACCESSIBLE_CLIENT")
            ?? throw new InvalidOperationException("Provide the AT-SPI entry client.");
        var culture = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CULTURE") ?? "en-US";
        var expectedName = LocalizedFolderText(culture).Name;
        var previousCulture = CultureInfo.CurrentUICulture;
        var root = Directory.CreateTempSubdirectory("rpf-accessible-folder-edit-");
        var activate = Environment.GetEnvironmentVariable("RPF_FOLDER_ACCESSIBLE_ACTIVATE_TESTS") == "1";
        var veto = Environment.GetEnvironmentVariable("RPF_FOLDER_ACCESSIBLE_VETO_TESTS") == "1";
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var selected = root.CreateSubdirectory(AccessibleChildName).FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, FolderName = "previous", AddToRecent = false };
            using var driver = new AccessibleEditDriver(root.FullName, clientPath, expectedName, AccessibleChildName, activate, veto, dialog);
            dialog.FolderOk += (_, args) => driver.Observe(args);
            var result = DriveAccessible(() => dialog.ShowDialog(), driver.Step);
            await AssertAccessibleEditResult((driver.Submitted, driver.AccessibleName, result, driver.Count, driver.Observed, dialog.FolderName), expectedName, selected, veto);
            await AssertAccessibleRetry(driver, veto, selected);
            await AssertAccessibleActivation(driver.Client, activate);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
            root.Delete(recursive: true);
        }
    }

    /// <summary>Surfaces an activation failure while the chooser is still open.</summary>
    /// <param name="client">The optional activation client.</param>
    private static void CheckAccessibleActivation(Process? client) => _ = client is null || AccessibleEditCompleted(client);

    /// <summary>Checks the public result and callback from an accessible entry edit.</summary>
    /// <param name="actual">The observed dialog state.</param>
    /// <param name="expectedName">The expected accessible name.</param>
    /// <param name="selected">The expected selected directory.</param>
    /// <param name="veto">Whether the first selection was rejected.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAccessibleEditResult(
        (bool Submitted, string? Name, bool? Result, int Count, string? Observed, string Folder) actual,
        string expectedName,
        string selected,
        bool veto)
    {
        await Assert.That(actual.Submitted).IsTrue();
        await Assert.That(actual.Name).IsEqualTo(expectedName);
        await Assert.That(actual.Result).IsTrue();
        const int retryCount = 2;
        await Assert.That(actual.Count).IsEqualTo(veto ? retryCount : 1);
        await Assert.That(actual.Observed).IsEqualTo(selected);
        await Assert.That(actual.Folder).IsEqualTo(selected);
    }

    /// <summary>Checks the first callback and restored selection before a veto retry.</summary>
    /// <param name="driver">The chooser driver.</param>
    /// <param name="veto">Whether the first selection was rejected.</param>
    /// <param name="selected">The expected tentative path.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAccessibleRetry(AccessibleEditDriver driver, bool veto, string selected)
    {
        if (!veto)
        {
            return;
        }

        await Assert.That(driver.FirstObserved).IsEqualTo(selected);
        await Assert.That(driver.RestoredBeforeRetry).IsTrue();
        await Assert.That(driver.SameWindowBeforeRetry).IsTrue();
        await Assert.That(driver.Retried).IsTrue();
    }

    /// <summary>Checks the external activation process when that path was selected.</summary>
    /// <param name="client">The activation client, if used.</param>
    /// <param name="activate">Whether external activation was requested.</param>
    /// <returns>The assertion task.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Reliability",
        "SST2499",
        Justification = "The client exits on its own within the wait; a client killed by a signal reports a nonzero code and fails the same assertion.")]
    private static async Task AssertAccessibleActivation(Process? client, bool activate)
    {
        if (!activate)
        {
            return;
        }

        await Assert.That(client).IsNotNull();
        const int activationTimeoutSeconds = 10;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(activationTimeoutSeconds));
        await client!.WaitForExitAsync(timeout.Token);
        await Assert.That(client.ExitCode).IsEqualTo(0);
    }

    /// <summary>Waits for the chooser while rejecting unexpected warnings.</summary>
    /// <param name="window">The chooser or prompt.</param>
    /// <param name="message">Whether the active window is a prompt.</param>
    /// <param name="tick">The automation tick.</param>
    /// <param name="entry">The folder-name entry, if found.</param>
    /// <param name="directory">The expected initial directory.</param>
    /// <param name="submitted">Whether selection was submitted.</param>
    /// <returns>Whether the entry is ready for editing.</returns>
    private static bool AccessibleEditReady(nint window, bool message, int tick, nint entry, string directory, bool submitted)
    {
        if (message)
        {
            throw new InvalidOperationException("The accessible folder edit unexpectedly opened a prompt.");
        }

        return !submitted && tick >= SelectionTick && entry != 0 && CurrentFolder(window) == directory;
    }

    /// <summary>Checks whether the independent edit finished successfully.</summary>
    /// <param name="client">The running accessibility client.</param>
    /// <returns>Whether the edit completed.</returns>
    private static bool AccessibleEditCompleted(Process client)
    {
        var exited = client.HasExited;
        if (exited && client.ExitCode != 0)
        {
            throw new InvalidOperationException($"AT-SPI entry edit failed with exit code {client.ExitCode}.");
        }

        return exited;
    }

    /// <summary>Starts the AT-SPI client with an entry name and replacement text.</summary>
    /// <param name="path">The client assembly.</param>
    /// <param name="name">The expected accessible name.</param>
    /// <param name="text">The replacement text.</param>
    /// <param name="activate">Whether to invoke the entry's activation action.</param>
    /// <param name="retryMarker">The signal allowing a vetoed activation to be retried, if applicable.</param>
    /// <returns>The running client.</returns>
    private static Process StartAccessibleEntryEdit(string path, string name, string text, bool activate, string? retryMarker)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        start.ArgumentList.Add(path);
        var mode = activate ? "--edit-activate-entry" : "--edit-entry";
        if (retryMarker is not null)
        {
            mode = "--edit-activate-retry";
        }

        start.ArgumentList.Add(mode);
        start.ArgumentList.Add(name);
        start.ArgumentList.Add(text);
        if (retryMarker is not null)
        {
            start.ArgumentList.Add(retryMarker);
        }

        return Process.Start(start) ?? throw new InvalidOperationException("Could not start the AT-SPI entry editor.");
    }

    /// <summary>Coordinates the external edit and optional activation while the chooser is open.</summary>
    /// <param name="directory">The expected initial directory.</param>
    /// <param name="clientPath">The client assembly.</param>
    /// <param name="name">The entry's accessible name.</param>
    /// <param name="text">The replacement text.</param>
    /// <param name="activate">Whether the client activates the entry.</param>
    /// <param name="veto">Whether the first callback rejects the selection.</param>
    /// <param name="dialog">The dialog under test.</param>
    private sealed class AccessibleEditDriver(string directory, string clientPath, string name, string text, bool activate, bool veto, OpenFolderDialog dialog) : IDisposable
    {
        /// <summary>The number of stable chooser observations required before retrying.</summary>
        private const int RetryDelayTicks = 4;

        /// <summary>The signal permitting the client to retry a vetoed activation.</summary>
        private readonly string _retryMarker = Path.Combine(directory, ".rpf-accessibility-retry");

        /// <summary>Counts stable observations after a veto.</summary>
        private int _retryTicks;

        /// <summary>The native chooser used for the first attempt.</summary>
        private nint _firstWindow;

        /// <summary>Gets the external client.</summary>
        internal Process? Client { get; private set; }

        /// <summary>Gets whether submission was requested.</summary>
        internal bool Submitted { get; private set; }

        /// <summary>Gets the observed accessible name.</summary>
        internal string? AccessibleName { get; private set; }

        /// <summary>Gets the callback count.</summary>
        internal int Count { get; private set; }

        /// <summary>Gets the callback's selected path.</summary>
        internal string? Observed { get; private set; }

        /// <summary>Gets the first callback's selected path.</summary>
        internal string? FirstObserved { get; private set; }

        /// <summary>Gets whether the prior selection was restored before retrying.</summary>
        internal bool RestoredBeforeRetry { get; private set; }

        /// <summary>Gets whether the same native chooser remained open for the retry.</summary>
        internal bool SameWindowBeforeRetry { get; private set; }

        /// <summary>Gets whether the vetoed selection was retried.</summary>
        internal bool Retried { get; private set; }

        /// <inheritdoc />
        public void Dispose() => StopAccessibleClient(Client);

        /// <summary>Records the dialog's tentative selected path.</summary>
        /// <param name="args">The callback's cancellation state.</param>
        internal void Observe(CancelEventArgs args)
        {
            Count++;
            Observed = dialog.FolderName;
            if (Count != 1)
            {
                return;
            }

            FirstObserved = Observed;
            args.Cancel = veto;
        }

        /// <summary>Advances the entry edit without blocking GTK event delivery.</summary>
        /// <param name="window">The chooser or prompt.</param>
        /// <param name="message">Whether the active window is a prompt.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            CheckAccessibleActivation(Client);
            var entry = FindFolderNameEntry(window);
            PrepareRetry(window, message, tick, entry);
            if (!AccessibleEditReady(window, message, tick, entry, directory, Submitted))
            {
                return;
            }

            if (Client is null)
            {
                if (!Retried)
                {
                    _firstWindow = window;
                }

                Client = StartAccessibleEntryEdit(clientPath, name, text, activate, veto ? _retryMarker : null);
            }

            if (!activate && (!AccessibleEditCompleted(Client) || EntryText(entry) != text))
            {
                return;
            }

            var accessible = NativeMethods.WidgetAccessible(entry);
            AccessibleName = accessible == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.AccessibleName(accessible));
            Submitted = true;
            if (activate)
            {
                return;
            }

            ClickFolderSelect(window);
        }

        /// <summary>Signals the client when a vetoed chooser is ready for a retry.</summary>
        /// <param name="window">The chooser or prompt.</param>
        /// <param name="message">Whether a prompt is active.</param>
        /// <param name="tick">The automation tick.</param>
        /// <param name="entry">The folder-name entry, if present.</param>
        private void PrepareRetry(nint window, bool message, int tick, nint entry)
        {
            if (!veto || Retried || !Submitted || Count != 1 || Client is null ||
                !AccessibleEditReady(window, message, tick, entry, directory, submitted: false))
            {
                return;
            }

            RestoredBeforeRetry = dialog.FolderName == "previous";
            SameWindowBeforeRetry = window == _firstWindow;
            _retryTicks++;
            if (_retryTicks < RetryDelayTicks)
            {
                return;
            }

            File.WriteAllText(_retryMarker, string.Empty);
            Retried = true;
        }
    }
}

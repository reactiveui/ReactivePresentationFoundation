// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Allows time for a separate AT-SPI client and asynchronous tree loading.</summary>
    private const int AccessibleMaximumTicks = 600;

    /// <summary>Runs either the accessibility check or the full rooted-tree scenario.</summary>
    /// <returns>The assertion task.</returns>
    private static Task ExecuteRootTreeScenario()
    {
        if (Environment.GetEnvironmentVariable("RPF_DIALOG_BUTTON_FOCUSED_TESTS") == "1")
        {
            return VerifyGtkButtonLabels();
        }

        return Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBILITY_FOCUSED_TESTS") == "1"
            ? VerifyRootTreeAccessibleName()
            : VerifyFolderRootTreeScenario();
    }

    /// <summary>The supplemental tree exposes a name through GTK's accessibility object.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeAccessibleName()
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        var directory = Directory.CreateTempSubdirectory("rpf-accessible-tree-");
        Process? client = null;
        try
        {
            const string AccessibleChildName = "rpf-atspi-child";
            _ = Directory.CreateDirectory(Path.Combine(directory.FullName, AccessibleChildName));
            var expectedName = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_NAME") ?? "Folder navigation";
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CULTURE") ?? "en-US");
            var dialog = new OpenFolderDialog { RootDirectory = directory.FullName, AddToRecent = false };
            string? acceptedFolder = null;
            dialog.FolderOk += (_, _) => acceptedFolder = dialog.FolderName;
            var clientPath = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CLIENT");
            var missingName = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CLIENT_MISSING") == "1";
            int? clientExit = null;
            string? accessibleName = null;
            var navigationObserved = false;
            var found = false;
            var result = DriveAccessible(() => dialog.ShowDialog(), (window, message, _) =>
            {
                if (message)
                {
                    return;
                }

                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                found = true;
                var accessible = NativeMethods.WidgetAccessible(tree);
                accessibleName = accessible == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.AccessibleName(accessible));
                if (clientPath is not null)
                {
                    client ??= StartAccessibleClient(clientPath, expectedName, Path.GetFileName(directory.FullName), AccessibleChildName, missingName ? $"rpf-absent-tree-{Guid.NewGuid():N}" : null);
                    if (!client.HasExited)
                    {
                        return;
                    }

                    clientExit = client.ExitCode;
                    navigationObserved = CurrentFolder(window) == Path.Combine(directory.FullName, AccessibleChildName);
                    if (clientExit == (missingName ? 1 : 0) && !navigationObserved)
                    {
                        return;
                    }
                }

                NativeMethods.Respond(window, clientPath is not null && clientExit == (missingName ? 1 : 0) ? Accept : Cancel);
            });
            await AssertAccessibleClient(found, accessibleName, expectedName, clientPath, clientExit, missingName, navigationObserved);
            await AssertAccessibleAcceptance(dialog, clientPath, Path.Combine(directory.FullName, AccessibleChildName), acceptedFolder, result);
        }
        finally
        {
            StopAccessibleClient(client);
            CultureInfo.CurrentUICulture = previousCulture;
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Checks the accepted folder and callback after accessible navigation.</summary>
    /// <param name="dialog">The dialog under test.</param>
    /// <param name="clientPath">The optional client path.</param>
    /// <param name="expected">The folder selected by the client.</param>
    /// <param name="acceptedFolder">The folder reported by the callback.</param>
    /// <param name="result">The modal result.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAccessibleAcceptance(OpenFolderDialog dialog, string? clientPath, string expected, string? acceptedFolder, bool? result)
    {
        if (clientPath is null)
        {
            await Assert.That(result).IsFalse();
            return;
        }

        await Assert.That(result).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(expected);
        await Assert.That(acceptedFolder).IsEqualTo(expected);
    }

    /// <summary>Checks the optional external client's navigation.</summary>
    /// <param name="found">Whether the tree was found.</param>
    /// <param name="accessibleName">The observed name.</param>
    /// <param name="expectedName">The expected name.</param>
    /// <param name="clientPath">The optional client path.</param>
    /// <param name="clientExit">The observed exit code.</param>
    /// <param name="missingName">Whether an absent name was requested.</param>
    /// <param name="navigationObserved">Whether the chooser navigated.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAccessibleClient(bool found, string? accessibleName, string expectedName, string? clientPath, int? clientExit, bool missingName, bool navigationObserved)
    {
        await Assert.That(found).IsTrue();
        await Assert.That(accessibleName).IsEqualTo(expectedName);
        if (clientPath is null)
        {
            return;
        }

        await Assert.That(clientExit).IsEqualTo(missingName ? 1 : 0);
        await Assert.That(navigationObserved).IsTrue();
    }

    /// <summary>Runs a chooser with enough time for the external accessibility client.</summary>
    /// <typeparam name="T">The dialog result type.</typeparam>
    /// <param name="show">The modal operation.</param>
    /// <param name="step">The periodic native observation.</param>
    /// <returns>The dialog result.</returns>
    private static T DriveAccessible<T>(Func<T> show, Action<nint, bool, int> step) => Drive(show, step, AccessibleMaximumTicks);

    /// <summary>Starts a separate AT-SPI client for the localized tree name.</summary>
    /// <param name="path">The client assembly path.</param>
    /// <param name="expectedName">The expected accessible name.</param>
    /// <param name="rootName">The expected root row name.</param>
    /// <param name="childName">The expected child after expanding the root.</param>
    /// <param name="missingName">An optional name the client should not find.</param>
    /// <returns>The running process.</returns>
    private static Process StartAccessibleClient(string path, string expectedName, string rootName, string childName, string? missingName)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        start.ArgumentList.Add(path);
        start.ArgumentList.Add(expectedName);
        start.ArgumentList.Add(rootName);
        start.ArgumentList.Add(childName);
        if (missingName is not null)
        {
            start.ArgumentList.Add(missingName);
        }

        return Process.Start(start) ?? throw new InvalidOperationException("Could not start the AT-SPI client.");
    }

    /// <summary>Stops and releases an unfinished accessibility client.</summary>
    /// <param name="client">The optional client process.</param>
    private static void StopAccessibleClient(Process? client)
    {
        if (client is null)
        {
            return;
        }

        if (!client.HasExited)
        {
            client.Kill(entireProcessTree: true);
        }

        client.Dispose();
    }

    /// <summary>Declares the GTK accessibility queries used by this native scenario.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a widget's borrowed accessibility object.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>The accessibility object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_accessible")]
        internal static partial nint WidgetAccessible(nint widget);

        /// <summary>Gets an accessibility object's borrowed UTF-8 name.</summary>
        /// <param name="accessible">The accessibility object.</param>
        /// <returns>The name pointer.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatk-1.0.so.0", EntryPoint = "atk_object_get_name")]
        internal static partial nint AccessibleName(nint accessible);
    }
}

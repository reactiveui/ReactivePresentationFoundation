// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Runs either the accessibility check or the full rooted-tree scenario.</summary>
    /// <returns>The assertion task.</returns>
    private static Task ExecuteRootTreeScenario() => Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBILITY_FOCUSED_TESTS") == "1"
        ? VerifyRootTreeAccessibleName()
        : VerifyFolderRootTreeScenario();

    /// <summary>The supplemental tree exposes a name through GTK's accessibility object.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeAccessibleName()
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        var directory = Directory.CreateTempSubdirectory("rpf-accessible-tree-");
        try
        {
            var requestedCulture = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_CULTURE") ?? "en-US";
            var expectedName = Environment.GetEnvironmentVariable("RPF_ROOT_ACCESSIBLE_NAME") ?? "Folder navigation";
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(requestedCulture);
            var dialog = new OpenFolderDialog { RootDirectory = directory.FullName, AddToRecent = false };
            string? accessibleName = null;
            var found = false;
            var result = Drive(() => dialog.ShowDialog(), (window, message, _) =>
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
                NativeMethods.Respond(window, Cancel);
            });

            await Assert.That(found).IsTrue();
            await Assert.That(accessibleName).IsEqualTo(expectedName);
            await Assert.That(result).IsFalse();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
            directory.Delete(recursive: true);
        }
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

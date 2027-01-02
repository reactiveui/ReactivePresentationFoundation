// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the production error reader and release import against real GLib storage.</summary>
public sealed partial class GLibErrorIntegrationTests
{
    /// <summary>The GLib shared library used by the Linux implementation.</summary>
    private const string GLib = "libglib-2.0.so.0";

    /// <summary>Failure details remain managed values after production GLib cleanup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RealGLibErrorIsCopiedBeforeProductionRelease()
    {
        Skip.Unless(OperatingSystem.IsLinux(), "Real GLib integration requires Linux; Windows and macOS do not use the Linux GLib import.");
        const int code = -17;
        const string message = "Permission denied — dossier 日本語";
        const string folder = "folder";
        var domain = QuarkFromString("rpf-shortcut-integration-error");
        var frees = 0;
        nint allocatedError = 0;
        nint releasedError = 0;
        Exception? failure = null;
        try
        {
            GtkShortcutInstaller.Install(0, folder, Add, Free);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        // Every assertion happens after FreeError has returned; no freed native memory is read.
        await Assert.That(allocatedError).IsNotEqualTo(nint.Zero);
        await Assert.That(releasedError).IsEqualTo(allocatedError);
        await Assert.That(frees).IsEqualTo(1);
        await Assert.That(failure).IsTypeOf<IOException>();
        await Assert.That(failure?.Data["GtkShortcutPath"]).IsEqualTo(folder);
        await Assert.That(failure?.Data["GErrorDomain"]).IsEqualTo(domain);
        await Assert.That(failure?.Data["GErrorCode"]).IsEqualTo(code);
        await Assert.That(failure?.Data["GErrorMessage"]).IsEqualTo(message);

        int Add(nint chooser, string path, out nint error)
        {
            _ = chooser;
            _ = path;
            error = NewErrorLiteral(domain, code, message);
            allocatedError = error;
            return 0;
        }

        void Free(nint error)
        {
            frees++;

            // Count a duplicate release without crashing the test process through a double free.
            if (frees != 1)
            {
                return;
            }

            NativeMethods.FreeError(error);
            releasedError = error;
        }
    }

    /// <summary>Creates a real GLib error with an owned UTF-8 message.</summary>
    /// <param name="domain">The error domain quark.</param>
    /// <param name="code">The error code.</param>
    /// <param name="message">The literal message.</param>
    /// <returns>The owned GError pointer.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_error_new_literal", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint NewErrorLiteral(uint domain, int code, string message);

    /// <summary>Interns a GLib error domain.</summary>
    /// <param name="value">The domain name.</param>
    /// <returns>The domain quark.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GLib, EntryPoint = "g_quark_from_string", StringMarshalling = StringMarshalling.Utf8)]
    private static partial uint QuarkFromString(string value);
}

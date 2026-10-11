// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Checks synchronous GTK shortcut registration and owns the returned GLib error.</summary>
internal static class GtkShortcutInstaller
{
    /// <summary>Registers a shortcut and returns an optional owned GLib error.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="path">The shortcut directory.</param>
    /// <param name="error">The owned error pointer.</param>
    /// <returns>The GTK Boolean result.</returns>
    internal delegate int AddShortcut(nint chooser, string path, out nint error);

    /// <summary>Installs a shortcut, preserving native failure details before releasing their storage.</summary>
    /// <param name="chooser">The native chooser.</param>
    /// <param name="path">The shortcut directory.</param>
    /// <param name="add">The native registration operation.</param>
    /// <param name="freeError">The native error release operation.</param>
    internal static void Install(nint chooser, string path, AddShortcut add, Action<nint> freeError)
    {
        nint error = 0;
        try
        {
            if (add(chooser, path, out error) != 0)
            {
                return;
            }

            // GError contains a guint32 domain, gint code and a pointer to a UTF-8 message.
            var message = error == 0 ? null : Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(error, sizeof(uint) + sizeof(int)));
            var failure = new IOException($"GTK could not add shortcut folder '{path}': {message ?? "no native error was provided"}.");
            failure.Data["GtkShortcutPath"] = path;
            if (error != 0)
            {
                failure.Data["GErrorDomain"] = unchecked((uint)Marshal.ReadInt32(error));
                failure.Data["GErrorCode"] = Marshal.ReadInt32(error, sizeof(uint));
                failure.Data["GErrorMessage"] = message;
            }

            throw failure;
        }
        catch (Exception failure)
        {
            if (error != 0)
            {
                var ownedError = error;
                error = 0;
                try
                {
                    freeError(ownedError);
                }
                catch (Exception cleanupFailure)
                {
                    throw new AggregateException(failure, cleanupFailure);
                }
            }

            throw;
        }
        finally
        {
            if (error != 0)
            {
                freeError(error);
            }
        }
    }
}

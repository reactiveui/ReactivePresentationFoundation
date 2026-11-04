// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks that invalid X11 parent identities do not silently parent a chooser.</summary>
public sealed partial class X11GtkDialogOwnerTests
{
    /// <summary>Drives invalid owners on one GTK and dispatcher thread.</summary>
    /// <returns>The error and live-owner observations.</returns>
    private static (bool WrongDisplay, bool ZeroId, bool DestroyedId, bool LiveOwnerSurvived) RunInvalidOwners()
    {
        var connection = NativeMethods.OpenDisplay(null);
        if (connection == 0)
        {
            throw new InvalidOperationException("Could not open the isolated X11 display.");
        }

        var root = NativeMethods.DefaultRootWindow(connection);
        var live = NativeMethods.CreateSimpleWindow(connection, root, 0, 0, OwnerSize, OwnerSize, 0, 0, 0);
        var dead = NativeMethods.CreateSimpleWindow(connection, root, 0, 0, OwnerSize, OwnerSize, 0, 0, 0);
        _ = NativeMethods.DestroyWindow(connection, dead);
        _ = NativeMethods.Sync(connection, 0);
        var previous = PresentationRuntime.HostFactory;
        try
        {
            var display = Environment.GetEnvironmentVariable("DISPLAY")!;
            return (
                FailsForOwner((ulong)live, $"{display}-other", "The X11 dialog owner and GTK chooser use different displays."),
                FailsForOwner(0, display, "The X11 dialog owner does not have a valid window ID and display name."),
                FailsForOwner((ulong)dead, display, "The X11 dialog owner could not be imported or used as a transient parent."),
                OwnerExists(connection, live));
        }
        finally
        {
            PresentationRuntime.HostFactory = previous;
            _ = NativeMethods.DestroyWindow(connection, live);
            _ = NativeMethods.CloseDisplay(connection);
        }
    }

    /// <summary>Shows a chooser with an invalid host identity.</summary>
    /// <param name="xid">The advertised X11 window ID.</param>
    /// <param name="display">The advertised display name.</param>
    /// <param name="expectedMessage">The expected X11-specific failure.</param>
    /// <returns>Whether the chooser rejected the identity and restored its managed owner.</returns>
    private static bool FailsForOwner(ulong xid, string display, string expectedMessage)
    {
        var factory = new HostFactory(xid, display);
        PresentationRuntime.HostFactory = factory;
        var owner = new Window();
        try
        {
            owner.Show();
            try
            {
                _ = new OpenFolderDialog { Title = Title, AddToRecent = false }.ShowDialog(owner);
                return false;
            }
            catch (InvalidOperationException exception)
            {
                return owner.IsEnabled && exception.Message == expectedMessage &&
                    factory.Created is { ModalEntries: 1, ModalExits: 1 };
            }
        }
        finally
        {
            owner.Close();
        }
    }
}

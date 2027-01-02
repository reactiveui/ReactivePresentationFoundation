// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks shortcut error ownership without loading GTK.</summary>
public sealed class GtkShortcutInstallerTests
{
    /// <summary>The shortcut path.</summary>
    private const string Folder = "folder";

    /// <summary>The native error code.</summary>
    private const int ErrorCode = -17;

    /// <summary>The throwing seam outcome.</summary>
    private const int ThrowOutcome = 2;

    /// <summary>A release failure does not replace the registration failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CleanupFailurePreservesPrimaryFailure()
    {
        var primary = new IOException("registration failed");
        var cleanup = new InvalidOperationException("release failed");
        var failure = Capture(() => GtkShortcutInstaller.Install(0, Folder, Add, _ => throw cleanup));
        await Assert.That(failure).IsTypeOf<AggregateException>();
        var combined = (AggregateException)failure!;
        await Assert.That(combined.InnerExceptions[0]).IsSameReferenceAs(primary);
        await Assert.That(combined.InnerExceptions[1]).IsSameReferenceAs(cleanup);

        int Add(nint chooser, string path, out nint error)
        {
            _ = chooser;
            _ = path;
            error = 1;
            throw primary;
        }
    }

    /// <summary>A false result without a GError still fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FalseWithoutErrorThrows()
    {
        var frees = 0;
        var failure = Capture(() => GtkShortcutInstaller.Install(0, Folder, Add, _ => frees++));
        await Assert.That(failure).IsTypeOf<IOException>();
        await Assert.That(failure?.Data["GtkShortcutPath"]).IsEqualTo(Folder);
        await Assert.That(frees).IsEqualTo(0);

        static int Add(nint chooser, string path, out nint error)
        {
            _ = chooser;
            _ = path;
            error = 0;
            return 0;
        }
    }

    /// <summary>Owned errors are released even on success or an exception from the call seam.</summary>
    /// <param name="outcome">Zero fails, one succeeds, and two throws after assigning the error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task NativeErrorIsCopiedAndReleased(int outcome)
    {
        var message = Marshal.StringToCoTaskMemUTF8("Permission denied — folder");
        var nativeError = Marshal.AllocHGlobal(sizeof(uint) + sizeof(int) + IntPtr.Size);
        Marshal.WriteInt32(nativeError, unchecked((int)0xf1234567));
        Marshal.WriteInt32(nativeError, sizeof(uint), ErrorCode);
        Marshal.WriteIntPtr(nativeError, sizeof(uint) + sizeof(int), message);
        var frees = 0;
        var failure = Capture(() => GtkShortcutInstaller.Install(0, Folder, Add, Free));
        await Assert.That(frees).IsEqualTo(1);
        if (outcome == 0)
        {
            await Assert.That(failure).IsTypeOf<IOException>();
            await Assert.That(failure?.Data["GErrorDomain"]).IsEqualTo(0xf1234567U);
            await Assert.That(failure?.Data["GErrorCode"]).IsEqualTo(ErrorCode);
            await Assert.That(failure?.Data["GErrorMessage"]).IsEqualTo("Permission denied — folder");
        }
        else if (outcome == 1)
        {
            await Assert.That(failure).IsNull();
        }
        else
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        }

        int Add(nint chooser, string path, out nint error)
        {
            _ = chooser;
            _ = path;
            error = nativeError;
            return outcome == ThrowOutcome ? throw new InvalidOperationException("native seam failed") : outcome;
        }

        void Free(nint error)
        {
            frees++;
            Marshal.FreeCoTaskMem(message);
            Marshal.FreeHGlobal(error);
        }
    }

    /// <summary>Captures an operation's failure for assertions after native storage is freed.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The captured exception.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

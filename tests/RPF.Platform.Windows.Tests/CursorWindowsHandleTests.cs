// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows.Interop;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises a real HCURSOR without changing the desktop cursor.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed partial class CursorWindowsHandleTests
{
    /// <summary>A copied system cursor is released when its managed cursor is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnedNativeCursorIsReleasedOnDispose()
    {
        const int ArrowCursor = 32_512;
        var shared = NativeMethods.LoadCursorW(0, ArrowCursor);
        await Assert.That(shared).IsNotEqualTo(IntPtr.Zero);
        using var owned = new OwnedCursor(NativeMethods.CopyIcon(shared));
        await Assert.That(owned.IsInvalid).IsFalse();
        using var cursor = CursorInteropHelper.Create(owned);
        await Assert.That(owned.IsClosed).IsFalse();
        cursor.Dispose();
        await Assert.That(owned.IsClosed).IsTrue();
        await Assert.That(owned.ReleaseSucceeded).IsTrue();
    }

    /// <summary>Provides access to Windows cursor handles.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Loads the shared cursor.</summary>
        /// <param name="instance">The module handle.</param>
        /// <param name="name">The resource identifier.</param>
        /// <returns>The shared cursor handle.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint LoadCursorW(nint instance, nint name);

        /// <summary>Copies a cursor into an owned handle.</summary>
        /// <param name="icon">The original handle.</param>
        /// <returns>The copy.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CopyIcon(nint icon);

        /// <summary>Destroys a privately owned cursor.</summary>
        /// <param name="cursor">The copied cursor.</param>
        /// <returns>Whether Windows released the cursor.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DestroyCursor(nint cursor);
    }

    /// <summary>Records the native release result.</summary>
    private sealed class OwnedCursor : SafeHandle
    {
        /// <summary>Initializes a new instance of the <see cref="OwnedCursor"/> class.</summary>
        /// <param name="value">The copied handle.</param>
        internal OwnedCursor(nint value)
            : base(0, true) => SetHandle(value);

        /// <inheritdoc/>
        public override bool IsInvalid => handle == 0;

        /// <summary>Gets a value indicating whether Windows released the cursor.</summary>
        internal bool ReleaseSucceeded { get; private set; }

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => ReleaseSucceeded = NativeMethods.DestroyCursor(handle);
    }
}

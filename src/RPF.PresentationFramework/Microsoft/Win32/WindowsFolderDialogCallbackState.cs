// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Runtime.Versioning;

namespace Microsoft.Win32;

/// <summary>Preserves the first managed failure until the native dialog and its callbacks have been released.</summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsFolderDialogCallbackState
{
    /// <summary>Gets the first callback failure, retaining its original stack.</summary>
    internal ExceptionDispatchInfo? Error { get; private set; }

    /// <summary>Retains the first callback or cleanup failure.</summary>
    /// <param name="error">The managed failure to preserve.</param>
    internal void Capture(Exception error) => Error ??= ExceptionDispatchInfo.Capture(error);

    /// <summary>Records a callback failure and asks its still-owned dialog to close without throwing through native code.</summary>
    /// <param name="error">The managed callback failure.</param>
    /// <param name="dialog">The borrowed interface valid until the enclosing modal call returns.</param>
    internal void Record(Exception error, nint dialog)
    {
        Capture(error);

        // Close uses the raw COM function pointer and returns an HRESULT. There is
        // no managed COM marshaller that could turn a failed close into an exception.
        WindowsFolderDialog.CloseAfterCallbackFailure(dialog);
    }
}

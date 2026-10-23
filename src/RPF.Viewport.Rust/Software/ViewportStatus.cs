// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>The signed status codes of the version-one viewport contract.</summary>
internal static class ViewportStatus
{
    /// <summary>The call succeeded.</summary>
    internal const int Ok = 0;

    /// <summary>The work has not finished.</summary>
    internal const int Pending = 1;

    /// <summary>An argument is null, out of range or not finite.</summary>
    internal const int InvalidArgument = -1;

    /// <summary>A record version or size does not match.</summary>
    internal const int AbiMismatch = -2;

    /// <summary>The call came from a thread that does not own the context.</summary>
    internal const int WrongThread = -3;

    /// <summary>The handle does not name a live object.</summary>
    internal const int StaleHandle = -4;

    /// <summary>The revision is not newer than the current one.</summary>
    internal const int StaleRevision = -5;

    /// <summary>The operation would exceed a configured limit.</summary>
    internal const int BudgetExceeded = -6;

    /// <summary>The request is valid but not supported.</summary>
    internal const int Unsupported = -7;

    /// <summary>A required resource handle does not exist.</summary>
    internal const int MissingResource = -13;

    /// <summary>A resource is still referenced by the scene.</summary>
    internal const int ResourceInUse = -12;

    /// <summary>All frame slots are in use.</summary>
    internal const int Busy = -11;

    /// <summary>An unexpected failure occurred.</summary>
    internal const int InternalError = -14;
}

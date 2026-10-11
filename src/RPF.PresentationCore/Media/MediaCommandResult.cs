// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Immediate queue acceptance result; acceptance is not playback completion.</summary>
public enum MediaCommandResult
{
    /// <summary>The operation has been accepted.</summary>
    Accepted,

    /// <summary>The bounded command queue has no room.</summary>
    Busy,

    /// <summary>The source or provider does not support the operation.</summary>
    Unsupported,

    /// <summary>The source generation is no longer active.</summary>
    Stale,
}

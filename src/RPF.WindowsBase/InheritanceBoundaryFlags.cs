// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies the structural boundaries captured on an inheritance edge.</summary>
[Flags]
internal enum InheritanceBoundaryFlags
{
    /// <summary>The edge has no boundary.</summary>
    None = 0,

    /// <summary>The child stops inheritance after its own scope.</summary>
    SkipNext = 1,

    /// <summary>The parent stops inheritance before its own scope.</summary>
    SkipNow = 2,
}

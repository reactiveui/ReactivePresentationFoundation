// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Provides relative source mode behavior.</summary>
public enum RelativeSourceMode
{
    /// <summary>Selects the preceding displayed data occurrence.</summary>
    PreviousData = 0,
    /// <summary>Selects the owner of the target's control template.</summary>
    TemplatedParent = 1,
    /// <summary>Selects the binding target.</summary>
    Self = 2,
    /// <summary>Selects a matching ancestor in the target's parent chain.</summary>
    FindAncestor = 3
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Determines whether a path step selects a collection view's current item.</summary>
internal enum PathDrillIn
{
    /// <summary>Always resolves against the supplied object.</summary>
    Never,

    /// <summary>Selects the current item only when the supplied object lacks the property.</summary>
    IfNeeded,

    /// <summary>Selects the current item before resolving the property.</summary>
    Always,
}

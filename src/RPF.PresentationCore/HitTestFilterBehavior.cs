// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Controls visual-tree traversal during hit testing.</summary>
[SuppressMessage("Design", "CA1027", Justification = "WPF hit-test traversal modes preserve their public values and are compared as complete values rather than combined as flags.")]
public enum HitTestFilterBehavior
{
    /// <summary>Skips this node and its children.</summary>
    ContinueSkipSelfAndChildren = 0,

    /// <summary>Tests this node but skips its children.</summary>
    ContinueSkipChildren = 2,

    /// <summary>Skips this node but tests its children.</summary>
    ContinueSkipSelf = 4,

    /// <summary>Tests this node and its children.</summary>
    Continue = 6,

    /// <summary>Stops hit testing.</summary>
    Stop = 8,
}

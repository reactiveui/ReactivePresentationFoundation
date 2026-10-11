// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility.Mirror;

/// <summary>How much of the mirror a node owes a refresh, from cheapest to dearest.</summary>
[Flags]
internal enum RefreshKind : uint
{
    /// <summary>Nothing is owed.</summary>
    None = 0,

    /// <summary>The node's own data is read again.</summary>
    Data = 1,

    /// <summary>The child set is reconciled and each direct child's data is read again.</summary>
    Children = 2,

    /// <summary>The node and everything below it is read again.</summary>
    Subtree = 4,
}

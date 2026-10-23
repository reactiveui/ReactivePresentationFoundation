// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility;

/// <summary>The actions a node can offer, in the order they are numbered.</summary>
[Flags]
internal enum AccessibleActions : uint
{
    /// <summary>No action.</summary>
    None = 0,

    /// <summary>Invoke, offered as "click".</summary>
    Click = 1,

    /// <summary>Toggle, offered as "toggle".</summary>
    Toggle = 2,

    /// <summary>Expand or collapse, offered as "expand or contract".</summary>
    ExpandCollapse = 4,

    /// <summary>Select, offered as "select".</summary>
    Select = 8,
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility.Mirror;

/// <summary>The kinds of change a refresh found on a node.</summary>
[Flags]
internal enum AccessibleChangeKinds : uint
{
    /// <summary>Nothing changed.</summary>
    None = 0,

    /// <summary>The name changed.</summary>
    Name = 1,

    /// <summary>The description changed.</summary>
    Description = 2,

    /// <summary>The role changed.</summary>
    Role = 4,

    /// <summary>The state set changed.</summary>
    States = 8,

    /// <summary>The position or size changed.</summary>
    Bounds = 16,

    /// <summary>The text changed.</summary>
    Text = 32,

    /// <summary>The caret moved.</summary>
    Caret = 64,

    /// <summary>The text selection changed.</summary>
    Selection = 128,

    /// <summary>The value of a range element changed.</summary>
    Value = 256,

    /// <summary>The interfaces or actions the node offers changed.</summary>
    Capabilities = 512,

    /// <summary>An attribute such as the heading level changed.</summary>
    Attributes = 1024,
}

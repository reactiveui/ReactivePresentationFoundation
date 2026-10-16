// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.ComponentModel;

/// <summary>Specifies which properties a property query includes.</summary>
[Flags]
public enum PropertyFilterOptions
{
    /// <summary>Includes no properties.</summary>
    None = 0,

    /// <summary>Includes invalid properties.</summary>
    Invalid = 1,

    /// <summary>Includes properties with local values.</summary>
    SetValues = 2,

    /// <summary>Includes properties without local values.</summary>
    UnsetValues = 4,

    /// <summary>Includes valid properties.</summary>
    Valid = 8,

    /// <summary>Includes all property categories.</summary>
    All = Invalid | SetValues | UnsetValues | Valid,
}

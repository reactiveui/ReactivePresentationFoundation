// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml.Schema;

/// <summary>Specifies the locations where a XAML member can appear.</summary>
[Flags]
public enum AllowedMemberLocations
{
    /// <summary>No locations are allowed.</summary>
    None = 0,
    /// <summary>The member can appear as an attribute.</summary>
    Attribute = 1,
    /// <summary>The member can appear as a member element.</summary>
    MemberElement = 2,
    /// <summary>All member locations are allowed.</summary>
    Any = Attribute | MemberElement,
}

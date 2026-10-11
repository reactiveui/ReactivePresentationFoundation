// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Windows.Shell;

/// <summary>The <c>PROPERTYKEY</c> structure, which names a property of a shell object.</summary>
/// <param name="Format">The identifier of the group of properties.</param>
/// <param name="Identifier">The identifier of the property in the group.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct PropertyKey(Guid Format, uint Identifier)
{
    /// <summary>The title of an item: <c>PKEY_Title</c>.</summary>
    internal static readonly PropertyKey Title = new(new("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), TitleIdentifier);

    /// <summary>Marks a shortcut as a separator of the tasks category: <c>PKEY_AppUserModel_IsDestListSeparator</c>.</summary>
    internal static readonly PropertyKey IsSeparator = new(new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), SeparatorIdentifier);

    /// <summary>The identifier of <c>PKEY_Title</c> in its group.</summary>
    private const uint TitleIdentifier = 2;

    /// <summary>The identifier of the separator property in its group.</summary>
    private const uint SeparatorIdentifier = 6;
}

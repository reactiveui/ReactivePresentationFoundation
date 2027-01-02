// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace GtkSidebarOrdering;

/// <summary>Native section order observed in GTK 3.24.52.</summary>
internal enum Section
{
    /// <summary>The Invalid section.</summary>
    Invalid,

    /// <summary>The Computer section.</summary>
    Computer,

    /// <summary>The Mounts section.</summary>
    Mounts,

    /// <summary>The Cloud section.</summary>
    Cloud,

    /// <summary>The Bookmarks section.</summary>
    Bookmarks,

    /// <summary>The OtherLocations section.</summary>
    OtherLocations,
}

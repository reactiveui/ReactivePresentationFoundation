// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>The kind of a row in the dock menu.</summary>
internal enum MacDockMenuKind
{
    /// <summary>A row the user can choose, which runs a jump item.</summary>
    Item,

    /// <summary>A line between two groups.</summary>
    Separator,

    /// <summary>A disabled row with the name of a category.</summary>
    Heading,
}

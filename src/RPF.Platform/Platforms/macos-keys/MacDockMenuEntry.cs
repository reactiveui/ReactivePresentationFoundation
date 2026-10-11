// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>One row of the dock menu that a jump list becomes.</summary>
/// <param name="Kind">What the row is.</param>
/// <param name="Title">The text of a heading or an item; empty for a separator.</param>
/// <param name="Item">The jump item that runs when the row is chosen; null for headings and separators.</param>
internal readonly record struct MacDockMenuEntry(MacDockMenuKind Kind, string Title, JumpItem? Item);

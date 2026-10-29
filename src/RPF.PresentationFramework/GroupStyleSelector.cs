// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Selects a presentation style for a collection view group.</summary>
/// <param name="group">The group to present.</param>
/// <param name="level">The zero-based nesting level.</param>
/// <returns>The selected style, or null to use the level's configured style.</returns>
public delegate GroupStyle GroupStyleSelector(Data.CollectionViewGroup group, int level);

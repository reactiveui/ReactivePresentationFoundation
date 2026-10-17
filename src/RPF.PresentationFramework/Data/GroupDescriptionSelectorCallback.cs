// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Represents a method that selects a group description based on the parent group and its level.</summary>
/// <param name="group">The parent group.</param>
/// <param name="level">The level of the parent group.</param>
/// <returns>The group description selected for the parent group and its level.</returns>
public delegate GroupDescription GroupDescriptionSelectorCallback(CollectionViewGroup group, int level);

#nullable restore annotations

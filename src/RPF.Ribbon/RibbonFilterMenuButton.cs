// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon filter menu button.</summary>
[SuppressMessage("Design", "SST1436", Justification = "WPF declares this type without public members.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonFilterMenuButton : RibbonMenuButton;

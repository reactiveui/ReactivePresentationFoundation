// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon control size definition collection.</summary>
[SuppressMessage("Design", "SST1436", Justification = "WPF declares this type without public members.")]
public class RibbonControlSizeDefinitionCollection : FreezableCollection<RibbonControlSizeDefinition>;

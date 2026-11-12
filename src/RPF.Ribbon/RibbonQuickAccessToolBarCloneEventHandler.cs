// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the method that handles ribbon quick access tool bar clone event handler notifications.</summary>
/// <param name="sender">The sender.</param>
/// <param name="e">The e.</param>
[SuppressMessage("Naming", "CA1711", Justification = "WPF declares this delegate name.")]
public delegate void RibbonQuickAccessToolBarCloneEventHandler(object sender, RibbonQuickAccessToolBarCloneEventArgs e);

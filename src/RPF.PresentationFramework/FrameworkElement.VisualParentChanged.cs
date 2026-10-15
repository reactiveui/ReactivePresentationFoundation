// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Bridges canonical visual-parent notifications to the retained framework callback.</summary>
public partial class FrameworkElement
{
    /// <summary>Notifies the framework element that its physical parent has changed.</summary>
    /// <param name="oldParent">The captured previous parent, or null for attachment.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical FrameworkElement-declared override while delegating to the retained legacy callback.")]
#nullable disable annotations
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
#nullable restore annotations
    {
        base.OnVisualParentChanged(oldParent);
    }
}

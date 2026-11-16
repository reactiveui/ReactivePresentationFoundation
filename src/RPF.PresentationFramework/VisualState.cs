// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Describes one visual state of a control and the storyboard that applies it.</summary>
[ContentProperty("Storyboard")]
[RuntimeNameProperty("Name")]
public class VisualState : DependencyObject
{
    /// <summary>Gets or sets the name of the state.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the storyboard that applies the state.</summary>
    public Storyboard? Storyboard { get; set; }
}

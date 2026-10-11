// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/VisualTransition.cs.
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Describes the transition between two visual states of a group.</summary>
[ContentProperty("Storyboard")]
public class VisualTransition : DependencyObject
{
    /// <summary>Gets or sets the state the transition starts from, or null for any state.</summary>
    public string? From { get; set; }

    /// <summary>Gets or sets the state the transition ends in, or null for any state.</summary>
    public string? To { get; set; }

    /// <summary>Gets or sets the duration of a generated transition.</summary>
    [TypeConverter(typeof(DurationConverter))]
    public Duration GeneratedDuration { get; set; } = new(TimeSpan.Zero);

    /// <summary>Gets or sets the easing function of a generated transition.</summary>
    public IEasingFunction? GeneratedEasingFunction { get; set; }

    /// <summary>Gets or sets the storyboard that plays the transition.</summary>
    public Storyboard? Storyboard { get; set; }

    /// <summary>Gets a value indicating whether the transition applies to every change between states.</summary>
    internal bool IsDefault => From is null && To is null;

    /// <summary>Gets or sets a value indicating whether the generated storyboard of the running change has finished.</summary>
    internal bool DynamicStoryboardCompleted { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the explicit storyboard of the running change has finished.</summary>
    internal bool ExplicitStoryboardCompleted { get; set; } = true;
}

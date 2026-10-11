// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A directly constructed target with a dependency-property-backed label.</summary>
public sealed class GeneratedDependencyTarget : FrameworkElement
{
    /// <summary>The label dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(GeneratedDependencyTarget), new(string.Empty));

    /// <summary>Gets or sets the label.</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }
}

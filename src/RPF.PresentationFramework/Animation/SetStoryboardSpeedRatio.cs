// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Media.Animation;

/// <summary>Sets the speed ratio of a storyboard that a named <see cref="BeginStoryboard"/> began.</summary>
public sealed class SetStoryboardSpeedRatio : ControllableStoryboardAction
{
    /// <summary>Gets or sets the speed ratio to apply. The default is 1, which is normal speed.</summary>
    [DefaultValue(1)]
    public double SpeedRatio { get; set; } = 1D;

    /// <inheritdoc/>
    internal override void Apply(Storyboard storyboard, FrameworkElement frameworkElement) => storyboard.SetSpeedRatio(frameworkElement, SpeedRatio);

    /// <inheritdoc/>
    internal override void ApplyToContent(Storyboard storyboard, FrameworkContentElement contentElement) => storyboard.SetSpeedRatio(contentElement, SpeedRatio);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Media.Animation;

/// <summary>Seeks a storyboard that a named <see cref="BeginStoryboard"/> began.</summary>
public sealed class SeekStoryboard : ControllableStoryboardAction
{
    /// <summary>Gets or sets the offset to seek to.</summary>
    public TimeSpan Offset { get; set; }

    /// <summary>Gets or sets the point the offset is measured from.</summary>
    [DefaultValue(TimeSeekOrigin.BeginTime)]
    public TimeSeekOrigin Origin { get; set; } = TimeSeekOrigin.BeginTime;

    /// <summary>Reports whether the offset must be serialized. It is only when it differs from zero.</summary>
    /// <returns>Whether the offset is not zero.</returns>
    public bool ShouldSerializeOffset() => Offset != TimeSpan.Zero;

    /// <inheritdoc/>
    internal override void Apply(Storyboard storyboard, FrameworkElement frameworkElement) => storyboard.Seek(frameworkElement, Offset, Origin);

    /// <inheritdoc/>
    internal override void ApplyToContent(Storyboard storyboard, FrameworkContentElement contentElement) => storyboard.Seek(contentElement, Offset, Origin);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Jumps a storyboard that a named <see cref="BeginStoryboard"/> began to the end of its fill.</summary>
public sealed class SkipStoryboardToFill : ControllableStoryboardAction
{
    /// <inheritdoc/>
    internal override void Apply(Storyboard storyboard, FrameworkElement frameworkElement) => storyboard.SkipToFill(frameworkElement);

    /// <inheritdoc/>
    internal override void ApplyToContent(Storyboard storyboard, FrameworkContentElement contentElement) => storyboard.SkipToFill(contentElement);
}

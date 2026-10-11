// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Removes a storyboard that a named <see cref="BeginStoryboard"/> began.</summary>
public sealed class RemoveStoryboard : ControllableStoryboardAction
{
    /// <inheritdoc/>
    internal override void Apply(Storyboard storyboard, FrameworkElement frameworkElement) => storyboard.Remove(frameworkElement);

    /// <inheritdoc/>
    internal override void ApplyToContent(Storyboard storyboard, FrameworkContentElement contentElement) => storyboard.Remove(contentElement);
}

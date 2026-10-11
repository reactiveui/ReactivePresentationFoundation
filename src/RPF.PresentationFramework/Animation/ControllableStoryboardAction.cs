// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Media.Animation;

/// <summary>Controls a storyboard that a named <see cref="BeginStoryboard"/> began on the same element.</summary>
public abstract class ControllableStoryboardAction : TriggerAction
{
    /// <summary>Initializes a new instance of the <see cref="ControllableStoryboardAction"/> class.</summary>
    internal ControllableStoryboardAction()
    {
    }

    /// <summary>Gets or sets the name of the begin action whose storyboard this action controls.</summary>
    [DefaultValue(null)]
    public string? BeginStoryboardName { get; set; }

    /// <summary>Applies this action to the storyboard that the named begin action started.</summary>
    /// <param name="storyboard">The storyboard.</param>
    /// <param name="frameworkElement">The element the storyboard was begun for.</param>
    internal abstract void Apply(Storyboard storyboard, FrameworkElement frameworkElement);

    /// <summary>Applies this action to the storyboard that the named begin action started on a content element.</summary>
    /// <param name="storyboard">The storyboard.</param>
    /// <param name="contentElement">The content element the storyboard was begun for.</param>
    internal abstract void ApplyToContent(Storyboard storyboard, FrameworkContentElement contentElement);

    /// <summary>Finds the storyboard that a begin action started on a content element and applies this action to it.</summary>
    /// <param name="contentElement">The content element whose trigger fired.</param>
    internal override void InvokeForContent(FrameworkContentElement contentElement)
    {
        if (BeginStoryboardName is not { Length: > 0 } name || BeginStoryboard.FindStoryboard(contentElement, name) is not { } storyboard)
        {
            return;
        }

        ApplyToContent(storyboard, contentElement);
    }

    /// <summary>Finds the named storyboard and applies this action to it.</summary>
    /// <param name="frameworkElement">The element whose trigger fired.</param>
    internal override void Invoke(FrameworkElement frameworkElement)
    {
        if (BeginStoryboardName is not { Length: > 0 } name)
        {
            return;
        }

        if (BeginStoryboard.FindStoryboard(frameworkElement, name) is not { } storyboard)
        {
            return;
        }

        Apply(storyboard, frameworkElement);
    }
}

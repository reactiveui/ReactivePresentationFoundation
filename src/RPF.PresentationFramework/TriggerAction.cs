// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the base type for actions that an event trigger runs.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract trigger action base whose contract is internal to the framework.")]
public abstract class TriggerAction : DependencyObject
{
    /// <summary>Initializes a new instance of the <see cref="TriggerAction"/> class.</summary>
    internal TriggerAction()
    {
    }

    /// <summary>Runs the action against the element that owns the trigger.</summary>
    /// <param name="frameworkElement">The element that owns the trigger.</param>
    internal abstract void Invoke(FrameworkElement frameworkElement);

    /// <summary>Runs the action for a trigger of a template, whose names the action may refer to.</summary>
    /// <param name="frameworkElement">The element the template is applied to.</param>
    /// <param name="template">The template the trigger belongs to, or null for a trigger of a style.</param>
    internal virtual void InvokeForTemplate(FrameworkElement frameworkElement, FrameworkTemplate? template) => Invoke(frameworkElement);

    /// <summary>Runs the action against the content element that owns the trigger; an action that needs an element does nothing.</summary>
    /// <param name="contentElement">The content element that owns the trigger.</param>
    internal virtual void InvokeForContent(FrameworkContentElement contentElement)
    {
    }

    /// <summary>Makes the action usable from every thread, as the style or template that owns its trigger is.</summary>
    internal virtual void Seal() => DetachFromDispatcher();
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace System.Windows.Media.Animation;

/// <summary>Begins a storyboard when its trigger fires, so later controllable actions can reach it by name.</summary>
[ContentProperty("Storyboard")]
[RuntimeNameProperty("Name")]
public sealed class BeginStoryboard : TriggerAction
{
    /// <summary>Identifies the storyboard this action begins.</summary>
    public static readonly DependencyProperty StoryboardProperty = DependencyProperty.Register(nameof(Storyboard), typeof(Storyboard), typeof(BeginStoryboard));

    /// <summary>Stores the storyboards begun by named actions, keyed by element and then by name.</summary>
    private static readonly ConditionalWeakTable<DependencyObject, Dictionary<string, Storyboard>> NamedStoryboards = new();

    /// <summary>The storyboard of a sealed action, kept outside the property store so that every thread can begin it.</summary>
    private Storyboard? _sealedStoryboard;

    /// <summary>Gets or sets how existing animations on the targets are handled when the storyboard begins.</summary>
    [DefaultValue(HandoffBehavior.SnapshotAndReplace)]
    public HandoffBehavior HandoffBehavior { get; set; } = HandoffBehavior.SnapshotAndReplace;

    /// <summary>Gets or sets the name that controllable actions use to reach this storyboard.</summary>
    [DefaultValue(null)]
    public string? Name { get; set; }

    /// <summary>Gets or sets the storyboard this action begins.</summary>
    [DefaultValue(null)]
    public Storyboard? Storyboard
    {
        get => (Storyboard?)GetValue(StoryboardProperty);
        set => SetValue(StoryboardProperty, value);
    }

    /// <summary>Finds the storyboard that a named begin action started on an element.</summary>
    /// <param name="element">The element the storyboard was begun for.</param>
    /// <param name="name">The name of the begin action.</param>
    /// <returns>The storyboard, or null when none was begun under the name.</returns>
    internal static Storyboard? FindStoryboard(DependencyObject element, string name) =>
        NamedStoryboards.TryGetValue(element, out var names) && names.TryGetValue(name, out var storyboard) ? storyboard : null;

    /// <summary>Begins the storyboard for an element and records it under the action's name.</summary>
    /// <param name="frameworkElement">The element whose trigger fired.</param>
    internal override void Invoke(FrameworkElement frameworkElement)
    {
        if ((_sealedStoryboard ?? Storyboard) is not { } storyboard)
        {
            return;
        }

        storyboard.Begin(frameworkElement, HandoffBehavior, true);
        RegisterName(frameworkElement, storyboard);
    }

    /// <summary>Begins the storyboard for a content element and records it under the action's name.</summary>
    /// <param name="contentElement">The content element whose trigger fired.</param>
    internal override void InvokeForContent(FrameworkContentElement contentElement)
    {
        if ((_sealedStoryboard ?? Storyboard) is not { } storyboard)
        {
            return;
        }

        storyboard.Begin(contentElement, HandoffBehavior, true);
        RegisterName(contentElement, storyboard);
    }

    /// <summary>Begins the storyboard for an element, finding the targets it names among the parts of a template.</summary>
    /// <param name="frameworkElement">The element whose trigger fired.</param>
    /// <param name="template">The template the trigger belongs to, or null for a trigger of a style.</param>
    internal override void InvokeForTemplate(FrameworkElement frameworkElement, FrameworkTemplate? template)
    {
        if (template is null)
        {
            Invoke(frameworkElement);
            return;
        }

        if ((_sealedStoryboard ?? Storyboard) is not { } storyboard)
        {
            return;
        }

        storyboard.Begin(frameworkElement, template, HandoffBehavior, true);
        RegisterName(frameworkElement, storyboard);
    }

    /// <summary>Freezes the storyboard, so that the action can begin it on every thread.</summary>
    internal override void Seal()
    {
        var storyboard = Storyboard;
        if (storyboard is { IsFrozen: false, CanFreeze: true })
        {
            storyboard.Freeze();
        }

        _sealedStoryboard = storyboard;
        base.Seal();
    }

    /// <summary>Records a storyboard under the action's name for an element.</summary>
    /// <param name="frameworkElement">The element the storyboard was begun for.</param>
    /// <param name="storyboard">The storyboard.</param>
    private void RegisterName(DependencyObject frameworkElement, Storyboard storyboard)
    {
        if (Name is not { Length: > 0 } name)
        {
            return;
        }

        NamedStoryboards.GetOrCreateValue(frameworkElement)[name] = storyboard;
    }
}

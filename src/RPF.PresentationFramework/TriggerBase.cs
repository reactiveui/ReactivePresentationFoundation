// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Trigger.cs, DataTrigger.cs and TriggerBase.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Defines setters applied while a trigger is active.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract with only virtual members.")]
public abstract class TriggerBase : DependencyObject, IStyleSealable
{
    /// <summary>Rejects edits after the owning style has been sealed.</summary>
    private bool _sealed;

    /// <summary>Stores the actions run when the trigger becomes active.</summary>
    private TriggerActionCollection? _enterActions;

    /// <summary>Stores the actions run when the trigger becomes inactive.</summary>
    private TriggerActionCollection? _exitActions;

    /// <summary>Initializes a new instance of the <see cref="TriggerBase"/> class.</summary>
    internal TriggerBase()
    {
    }

    /// <summary>Gets the setters applied when the conditions match.</summary>
    public SetterBaseCollection Setters { get; } = [];

    /// <summary>Gets the actions to run when the trigger becomes active.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerActionCollection EnterActions => _enterActions ??= [];

    /// <summary>Gets the actions to run when the trigger becomes inactive.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerActionCollection ExitActions => _exitActions ??= [];

    /// <summary>Gets a value indicating whether the trigger has actions to run when it becomes active or inactive.</summary>
    internal bool HasActions => _enterActions is { Count: > 0 } || _exitActions is { Count: > 0 };

    /// <summary>Rejects structural changes during or after sealing.</summary>
    internal void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("A sealed trigger cannot be changed.");
    }

    /// <summary>Runs the actions for the trigger becoming active or inactive.</summary>
    /// <param name="active">Whether the trigger became active.</param>
    /// <param name="element">The element or content element the trigger applies to.</param>
    /// <param name="template">The template the trigger belongs to, or null for a trigger of a style.</param>
    internal void InvokeActions(bool active, DependencyObject element, FrameworkTemplate? template)
    {
        if ((active ? _enterActions : _exitActions) is not { Count: > 0 } actions)
        {
            return;
        }

        for (var index = 0; index < actions.Count; index++)
        {
            if (element is FrameworkElement framework)
            {
                actions[index].InvokeForTemplate(framework, template);
            }
            else if (element is FrameworkContentElement content)
            {
                actions[index].InvokeForContent(content);
            }
        }
    }

    /// <summary>Visits definitions specific to a supported trigger type.</summary>
    /// <param name="context">The graph being sealed.</param>
    internal virtual void PrepareChildren(StyleSealContext context)
    {
    }

    /// <summary>Performs type-specific work before setter collections seal.</summary>
    internal virtual void SealBeforeSetters()
    {
    }

    /// <summary>Performs type-specific work after setter collections seal.</summary>
    internal virtual void SealAfterSetters()
    {
    }

    /// <inheritdoc/>
    void IStyleSealable.Seal(StyleSealContext context)
    {
        if (_sealed)
        {
            return;
        }

        SealBeforeSetters();
        context.Visit(Setters);
        SealAfterSetters();
        PrepareChildren(context);
        SealActions(_enterActions);
        SealActions(_exitActions);
        _sealed = true;
        DetachFromDispatcher();
    }

    /// <summary>Makes actions usable from every thread.</summary>
    /// <param name="actions">The actions, or null.</param>
    private static void SealActions(TriggerActionCollection? actions)
    {
        if (actions is null)
        {
            return;
        }

        foreach (var action in actions)
        {
            action.Seal();
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Trigger.cs, DataTrigger.cs and TriggerBase.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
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
    public TriggerActionCollection EnterActions => _enterActions ??= [];

    /// <summary>Gets the actions to run when the trigger becomes inactive.</summary>
    public TriggerActionCollection ExitActions => _exitActions ??= [];

    /// <summary>Rejects structural changes during or after sealing.</summary>
    internal void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("A sealed trigger cannot be changed.");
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
        _sealed = true;
        DetachFromDispatcher();
    }
}

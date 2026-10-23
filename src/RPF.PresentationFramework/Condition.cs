// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Condition.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Defines one dependency property or binding comparison.</summary>
public sealed class Condition
{
    /// <summary>Rejects edits after graph sealing.</summary>
    private bool _sealed;

    /// <summary>Gets or sets the observed dependency property.</summary>
    public DependencyProperty? Property
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the observed binding.</summary>
    public Data.Binding? Binding
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the matching value.</summary>
    public object? Value
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Seals before validating the condition, preserving ordered partial failure.</summary>
    /// <param name="useBindings">Whether this condition belongs to a data trigger.</param>
    internal void Seal(bool useBindings)
    {
        if (_sealed)
        {
            return;
        }

        _sealed = true;
        if (Property is not null && Binding is not null)
        {
            throw new InvalidOperationException("A condition cannot use both a property and a binding.");
        }

        if (useBindings ? Binding is null : Property is null)
        {
            throw new InvalidOperationException("A condition requires its trigger source.");
        }

        if (!useBindings && !Property!.IsValidValue(Value))
        {
            throw new InvalidOperationException("A condition value is invalid for the dependency property.");
        }

        StyleSealContext.SealValue(Value);
    }

    /// <summary>Rejects structural changes during or after sealing.</summary>
    private void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException("A sealed condition cannot be changed.");
    }
}

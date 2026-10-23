// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Applies setters when a dependency property matches a value.</summary>
public class Trigger : TriggerBase
{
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

    /// <inheritdoc/>
    internal override void SealBeforeSetters()
    {
        if (Property?.IsValidValue(Value) == false)
        {
            throw new InvalidOperationException("A trigger value is invalid for the dependency property.");
        }

        StyleSealContext.SealValue(Value);
    }
}

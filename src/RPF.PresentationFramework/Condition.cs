// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines one dependency property or binding comparison.</summary>
public sealed class Condition
{
    /// <summary>Gets or sets the observed dependency property.</summary>
    public DependencyProperty? Property
    {
        get;
        set
        {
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
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }
}

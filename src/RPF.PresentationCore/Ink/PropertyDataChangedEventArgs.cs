// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using SR = System.Windows.Ink.PropertyDataChangedEventArgsResources;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Provides data for a change to an ink object's custom property.</summary>
public class PropertyDataChangedEventArgs : EventArgs
{
    /// <summary>Stores the changed property's identifier.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private Guid _propertyGuid;

    /// <summary>Stores the new property value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private object _newValue;

    /// <summary>Stores the previous property value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private object _previousValue;

    /// <summary>Initializes a new instance of the <see cref="PropertyDataChangedEventArgs"/> class.</summary>
    /// <param name="propertyGuid">The identifier of the changed property.</param>
    /// <param name="newValue">The new property value.</param>
    /// <param name="previousValue">The previous property value.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and documented storage layout.")]
    public PropertyDataChangedEventArgs(Guid propertyGuid, object newValue, object previousValue)
    {
        if (newValue is null && previousValue is null)
        {
            throw new ArgumentException(SR.Format(SR.CannotBothBeNull, "newValue", "previousValue"));
        }

        _propertyGuid = propertyGuid;
        _newValue = newValue;
        _previousValue = previousValue;
    }

    /// <summary>Gets the identifier of the changed property.</summary>
    public Guid PropertyGuid
    {
        get { return _propertyGuid; }
    }

    /// <summary>Gets the new property value.</summary>
    public object NewValue
    {
        get { return _newValue; }
    }

    /// <summary>Gets the previous property value.</summary>
    public object PreviousValue
    {
        get { return _previousValue; }
    }
}

/// <summary>Represents a method that handles a change to an ink object's custom property.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The property-change event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF PropertyDataChangedEventHandler delegate name.")]
public delegate void PropertyDataChangedEventHandler(object sender, PropertyDataChangedEventArgs e);

#nullable restore annotations

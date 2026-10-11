// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

namespace System.Printing;

/// <summary>Provides data for a property-changed event.</summary>
public class PrintSystemObjectPropertyChangedEventArgs : EventArgs, IDisposable
{
    /// <summary>Stores the canonical property-name reference.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1309", Justification = "Preserve the genuine WPF private field name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private string propertyName;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemObjectPropertyChangedEventArgs"/> class.</summary>
    /// <param name="eventName">The name of the property that changed.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit canonical constructor metadata.")]
    public PrintSystemObjectPropertyChangedEventArgs(string eventName)
    {
        propertyName = eventName;
    }

    /// <summary>Gets the name of the property that changed.</summary>
    public string PropertyName => propertyName;

    /// <summary>Releases all resources used by this instance.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
        GC.KeepAlive(this);
    }

    /// <summary>Releases resources used by this instance.</summary>
    /// <param name="A_0"><see langword="true"/> to release managed and unmanaged resources; otherwise, <see langword="false"/>.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1707", Justification = "Preserve the canonical WPF parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1313", Justification = "Preserve the canonical WPF parameter name.")]
    protected virtual void Dispose(bool A_0)
    {
    }
}

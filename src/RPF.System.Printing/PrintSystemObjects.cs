// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>The base class of the collections of print system objects.</summary>
[SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract without abstract members.")]
public abstract class PrintSystemObjects : IDisposable
{
    /// <summary>Releases the collection.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the collection; the base class holds nothing.</summary>
    /// <param name="argument0">True when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool argument0)
    {
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/Filter.cpp.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>The base class of the components that process a print job: drivers and print processors.</summary>
[SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract without abstract members.")]
public abstract class PrintFilter : PrintSystemObject
{
    /// <summary>Initializes a new instance of the <see cref="PrintFilter"/> class.</summary>
    /// <param name="filterName">The name of the filter; the derived class assigns it.</param>
    internal PrintFilter(string filterName) => _ = filterName;

    /// <inheritdoc/>
    protected override void InternalDispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        try
        {
            base.InternalDispose(disposing);
        }
        finally
        {
            IsDisposed = true;
        }
    }
}

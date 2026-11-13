// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintProcessor.cpp.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a print processor.</summary>
public sealed class PrintProcessor : PrintFilter
{
    /// <summary>Ties the object to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>Initializes a new instance of the <see cref="PrintProcessor"/> class.</summary>
    /// <param name="name">The name of the object.</param>
    internal PrintProcessor(string name)
        : base(name) =>
        Name = name;

    /// <summary>Does nothing; the object has no properties to write.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the object.</exception>
    public override void Commit() => _access.VerifyAccess();

    /// <summary>Does nothing; the object has no properties to read.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the object.</exception>
    public override void Refresh() => Commit();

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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print processor.</summary>
public sealed class PrintProcessor : PrintFilter
{
    /// <summary>Initializes a new instance of the <see cref="PrintProcessor"/> class.</summary>
    internal PrintProcessor()
    {
    }

    /// <summary>Performs the commit operation.</summary>
    public override void Commit() => throw new NotSupportedException("PrintProcessor.Commit is not implemented by RPF yet.");

    /// <summary>Performs the refresh operation.</summary>
    public override void Refresh() => throw new NotSupportedException("PrintProcessor.Refresh is not implemented by RPF yet.");
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print driver.</summary>
public sealed class PrintDriver : PrintFilter
{
    /// <summary>Initializes a new instance of the <see cref="PrintDriver"/> class.</summary>
    internal PrintDriver()
    {
    }

    /// <summary>Performs the commit operation.</summary>
    public override void Commit() => throw new NotSupportedException("PrintDriver.Commit is not implemented by RPF yet.");

    /// <summary>Performs the refresh operation.</summary>
    public override void Refresh() => throw new NotSupportedException("PrintDriver.Refresh is not implemented by RPF yet.");
}

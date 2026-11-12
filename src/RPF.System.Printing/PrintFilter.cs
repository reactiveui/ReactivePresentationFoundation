// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print filter.</summary>
[SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract without abstract members.")]
public abstract class PrintFilter : PrintSystemObject
{
    /// <summary>Initializes a new instance of the <see cref="PrintFilter"/> class.</summary>
    internal PrintFilter()
    {
    }
}

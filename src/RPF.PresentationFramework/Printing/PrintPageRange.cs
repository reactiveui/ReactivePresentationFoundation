// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace MS.Internal.Printing;

/// <summary>The <c>PRINTPAGERANGE</c> structure.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct PrintPageRange
{
    /// <summary>Gets or sets the first page.</summary>
    internal uint From { get; set; }

    /// <summary>Gets or sets the last page.</summary>
    internal uint To { get; set; }
}

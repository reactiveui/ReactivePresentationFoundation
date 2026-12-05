// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Where a cluster stands in a number, as the numeric rules of the line breaker need it: <c>NU (NU | SY | IS)* (CL | CP)?</c>.</summary>
internal enum NumberContext
{
    /// <summary>The cluster is not part of a number.</summary>
    None,

    /// <summary>The cluster is a digit, or a symbol or separator that follows digits.</summary>
    Digits,

    /// <summary>The cluster is closing punctuation that ends a number.</summary>
    Closed,
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Defines immutable two-dimensional hit-test parameters.</summary>
[SuppressMessage("StyleSharp", "SST1496", Justification = "The WPF public hit-testing contract requires this abstract base type and its internal constructor.")]
public abstract class HitTestParameters
{
    /// <summary>Initializes a new instance of the <see cref="HitTestParameters"/> class.</summary>
    internal HitTestParameters()
    {
    }
}

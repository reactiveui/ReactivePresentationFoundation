// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Provides relative source behavior.</summary>
/// <param name = "mode">The mode value.</param>
public sealed class RelativeSource(RelativeSourceMode mode)
{
    /// <summary>Gets the mode.</summary>
    public RelativeSourceMode Mode { get; } = mode;
}

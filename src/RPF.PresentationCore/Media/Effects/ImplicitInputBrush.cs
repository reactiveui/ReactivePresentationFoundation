// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Effects;

/// <summary>Identifies the context-provided sampler input without exposing a new public brush type.</summary>
internal sealed class ImplicitInputBrush : Brush
{
    /// <inheritdoc/>
    internal override string ConvertToString(string? format, IFormatProvider? provider) => GetType().FullName!;

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ImplicitInputBrush();
}

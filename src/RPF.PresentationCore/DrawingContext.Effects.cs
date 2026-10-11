// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media.Effects;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides retained legacy effect scopes.</summary>
public abstract partial class DrawingContext
{
    /// <summary>Pushes a legacy effect scope whose rendering pipeline is retired.</summary>
    /// <param name="effect">The retained effect, or null.</param>
    /// <param name="effectInput">The retained input, or null for a new context input.</param>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete member is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    public abstract void PushEffect(BitmapEffect effect, BitmapEffectInput effectInput);
}

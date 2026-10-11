// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media.Effects;

namespace RPF.Presentation;

/// <summary>Records legacy effect scopes without executing the retired pipeline.</summary>
public partial class DrawingRecorder
{
    /// <inheritdoc/>
    [SuppressMessage("Design", "SST2310", Justification = "The obsolete override is required by the canonical WPF API.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    public override void PushEffect(BitmapEffect? effect, BitmapEffectInput? effectInput)
    {
        VerifyApiNonstructuralChange();
        effect?.VerifyAccess();
        effectInput?.VerifyAccess();
        RecordState(new EffectDrawCommand(effect, effectInput ?? new BitmapEffectInput()));
    }
}

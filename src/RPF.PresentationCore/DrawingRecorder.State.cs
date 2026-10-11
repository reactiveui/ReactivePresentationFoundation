// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Records paired drawing state scopes.</summary>
public partial class DrawingRecorder
{
    /// <summary>Counts open scopes without allocating a second stack beside retained commands.</summary>
    private int _stateDepth;

    /// <inheritdoc/>
    public override void PushTransform(Transform? transform)
    {
        VerifyApiNonstructuralChange();
        transform?.VerifyAccess();
        RecordState(new TransformDrawCommand(transform));
    }

    /// <inheritdoc/>
    public override void PushOpacityMask(Brush? opacityMask)
    {
        VerifyApiNonstructuralChange();
        opacityMask?.VerifyAccess();
        RecordState(new OpacityMaskDrawCommand(opacityMask));
    }

    /// <inheritdoc/>
    public override void PushOpacity(double opacity) => PushOpacity(opacity, null);

    /// <inheritdoc/>
    public override void PushOpacity(double opacity, AnimationClock? opacityAnimations)
    {
        VerifyApiNonstructuralChange();
        opacityAnimations?.VerifyAccess();
        if (opacityAnimations is not null && opacityAnimations.Timeline.TargetPropertyType != typeof(double))
        {
            throw new ArgumentException("The animation must produce doubles.", nameof(opacityAnimations));
        }

        RecordState(new OpacityDrawCommand(opacity, opacityAnimations));
    }

    /// <summary>Records a state transition with one shared stack for all entry points.</summary>
    /// <param name="command">The retained transition or leaf.</param>
    private void RecordState(DrawCommand command)
    {
        if (command is PopDrawCommand)
        {
            if (_stateDepth == 0)
            {
                throw new InvalidOperationException("The drawing context has no pushed state to restore.");
            }

            _stateDepth--;
        }
        else if (command is ClipDrawCommand or TransformDrawCommand or OpacityDrawCommand or EffectDrawCommand or OpacityMaskDrawCommand)
        {
            _stateDepth++;
        }

        _commands.Add(command);
    }
}

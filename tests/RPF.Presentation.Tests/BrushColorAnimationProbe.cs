// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises the actual typed clock contract without publishing a placeholder ColorAnimation API.</summary>
internal sealed class BrushColorAnimationProbe : System.Windows.Media.Animation.AnimationTimeline
{
    /// <inheritdoc/>
    public override Type TargetPropertyType => typeof(Color);

    /// <inheritdoc/>
    public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, System.Windows.Media.Animation.AnimationClock animationClock)
    {
        ArgumentNullException.ThrowIfNull(animationClock);
        ReadPreamble();
        animationClock.VerifyAccess();
        var progress = animationClock.CurrentProgress ?? 0;
        var red = (byte)Math.Round(byte.MaxValue * (1 - progress));
        var blue = (byte)Math.Round(byte.MaxValue * progress);
        return Color.FromArgb(byte.MaxValue, red, 0, blue);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BrushColorAnimationProbe();
}

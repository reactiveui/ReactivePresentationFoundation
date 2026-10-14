// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Immutable gain settings; providers apply them without changing the timeline.</summary>
/// <param name="Volume">Linear gain from zero through one.</param>
/// <param name="Balance">Left/right balance from minus one through one.</param>
/// <param name="IsMuted">Whether audible output is suppressed.</param>
public readonly record struct MediaMix(double Volume, double Balance, bool IsMuted)
{
    /// <summary>The default gain from the public WPF contract.</summary>
    private const double DefaultVolume = 0.5;

    /// <summary>Gets the WPF independent-mode defaults.</summary>
    public static MediaMix Default => new(DefaultVolume, 0, false);

    /// <summary>Validates finite bounded gain values.</summary>
    public void Validate()
    {
        if (double.IsFinite(Volume) && Volume >= 0 && Volume <= 1 && double.IsFinite(Balance) && Balance >= -1 && Balance <= 1)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(Volume), "Gain and balance must be finite and within their documented ranges.");
    }
}

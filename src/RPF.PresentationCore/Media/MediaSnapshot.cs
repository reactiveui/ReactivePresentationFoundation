// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>One consistent provider state snapshot; missing progress remains explicit.</summary>
/// <param name="SourceGeneration">The source identity.</param>
/// <param name="AcknowledgedSerial">The last applied command serial.</param>
/// <param name="Traversal">The current traversal identity, changed only by accepted seek/replay.</param>
/// <param name="State">Actual transport state.</param>
/// <param name="Position">Presentation time, measured at audible/device output when audio is present.</param>
/// <param name="IsBuffering">Whether the playable horizon is below the provider target.</param>
/// <param name="BufferingProgress">Known playable-horizon progress, or null.</param>
/// <param name="DownloadProgress">Known byte download progress, or null.</param>
public sealed record MediaSnapshot(
    ulong SourceGeneration,
    ulong AcknowledgedSerial,
    ulong Traversal,
    MediaPlaybackState State,
    TimeSpan Position,
    bool IsBuffering,
    double? BufferingProgress,
    double? DownloadProgress)
{
    /// <summary>Rejects malformed state records.</summary>
    public void Validate()
    {
        if (SourceGeneration != 0 && Position >= TimeSpan.Zero && Enum.IsDefined(State) && ValidProgress(BufferingProgress) && ValidProgress(DownloadProgress))
        {
            return;
        }

        throw new InvalidDataException("The provider returned an invalid media state snapshot.");
    }

    /// <summary>Validates optional finite progress without inventing an unknown value.</summary>
    /// <param name="value">The optional progress.</param>
    /// <returns>Whether the progress is valid.</returns>
    private static bool ValidProgress(double? value) => value is null || (double.IsFinite(value.Value) && value.Value >= 0 && value.Value <= 1);
}

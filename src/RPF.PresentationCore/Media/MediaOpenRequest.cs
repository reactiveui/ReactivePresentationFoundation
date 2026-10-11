// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Atomic initial configuration copied before asynchronous probing begins.</summary>
/// <param name="Source">An absolute URI supported by the selected provider.</param>
/// <param name="SourceGeneration">The managed source identity; never reused.</param>
/// <param name="Transport">The initial desired transport.</param>
/// <param name="Mix">The gain settings.</param>
/// <param name="SpeedRatio">The nonnegative finite playback rate.</param>
/// <param name="ScrubbingEnabled">Whether paused seeks publish a new displayed frame.</param>
/// <param name="Budget">Finite native resource limits.</param>
public sealed record MediaOpenRequest(Uri Source, ulong SourceGeneration, MediaTransport Transport, MediaMix Mix, double SpeedRatio, bool ScrubbingEnabled, MediaResourceBudget Budget);

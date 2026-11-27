// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.FFmpeg;

/// <summary>Reports the download state of a network source.</summary>
/// <param name="progress">The furthest byte received as a fraction of the length, or null when the length is unknown.</param>
/// <param name="buffering">Whether the source is waiting for data.</param>
internal delegate void NetworkProgressHandler(double? progress, bool buffering);

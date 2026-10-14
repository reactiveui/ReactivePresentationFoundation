// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace MediaTimelineCompileContract;

/// <summary>Checks named base calls bind to genuine MediaTimeline declarations; this class is compiled only.</summary>
public sealed class MediaTimelineNamedArguments : MediaTimeline
{
    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable source) => base.GetAsFrozenCore(source: source);

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable source) => base.GetCurrentValueAsFrozenCore(source: source);
}

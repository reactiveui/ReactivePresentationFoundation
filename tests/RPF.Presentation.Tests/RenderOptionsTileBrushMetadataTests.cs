// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies caching preferences expose the canonical tiled-brush browsing metadata.</summary>
public sealed class RenderOptionsTileBrushMetadataTests
{
    /// <summary>Verifies each caching getter targets TileBrush in its browsing annotation.</summary>
    /// <param name="methodName">The caching getter to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(RenderOptions.GetCachingHint))]
    [Arguments(nameof(RenderOptions.GetCacheInvalidationThresholdMinimum))]
    [Arguments(nameof(RenderOptions.GetCacheInvalidationThresholdMaximum))]
    public async Task CachingGetterTargetsTileBrush(string methodName)
    {
        var method = typeof(RenderOptions).GetMethod(methodName)!;
        var attribute = method.GetCustomAttribute<AttachedPropertyBrowsableForTypeAttribute>()!;
        await Assert.That(attribute.TargetType).IsEqualTo(typeof(TileBrush));
    }
}

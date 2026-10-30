// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>A value produced by the SDK-shaped custom type converter.</summary>
/// <param name="text">The original serialized text.</param>
public sealed class DeferrableContentBridgeIntegrationCustomConverterValue(string text)
{
    /// <summary>Gets the original serialized text.</summary>
    public string Text { get; } = text;
}

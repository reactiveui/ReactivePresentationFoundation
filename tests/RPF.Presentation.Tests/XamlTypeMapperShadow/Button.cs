// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests.XamlTypeMapperShadow;

/// <summary>A reflected button candidate outside the source-known namespace.</summary>
public sealed class Button
{
    /// <summary>Gets the name identifying this candidate.</summary>
    public string Name { get; } = nameof(Button);
}

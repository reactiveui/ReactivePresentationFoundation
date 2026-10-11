// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides declared ambient metadata for a retrieved object.</summary>
[Ambient]
public class XamlGetObjectCompletionParityAmbientBase
{
    /// <summary>Gets or sets an ambient property visible through the declared type.</summary>
    [Ambient]
    public string BaseValue { get; set; } = "base";

    /// <summary>Gets or sets the value returned by the ambient service probe.</summary>
    public object? Probe { get; set; }
}

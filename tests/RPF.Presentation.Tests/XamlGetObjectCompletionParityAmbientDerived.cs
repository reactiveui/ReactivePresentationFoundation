// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Adds ambient metadata absent from the declared retrieved type.</summary>
[Ambient]
public sealed class XamlGetObjectCompletionParityAmbientDerived : XamlGetObjectCompletionParityAmbientBase
{
    /// <summary>Gets or sets an ambient property declared only on the runtime type.</summary>
    [Ambient]
    public string DerivedValue { get; set; } = "derived";
}

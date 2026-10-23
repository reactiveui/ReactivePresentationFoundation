// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A scalar member fixture with a public getter and a private setter.</summary>
public sealed class AccessorVisibilityPrivateSetter
{
    /// <summary>Gets or privately sets the scalar value.</summary>
    public string PrivateSetterValue { get; private set; } = string.Empty;

    /// <summary>Assigns the value through the fixture's explicit public operation.</summary>
    /// <param name="value">The value to assign.</param>
    public void SetValue(string value) => PrivateSetterValue = value;
}

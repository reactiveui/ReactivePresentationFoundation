// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A fixture with a protected scalar setter.</summary>
public class AccessorVisibilityProtectedSetter
{
    /// <summary>Gets or protects assignment to the scalar value.</summary>
    public string ProtectedSetterValue { get; protected set; } = string.Empty;
}

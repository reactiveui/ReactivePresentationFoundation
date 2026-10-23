// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A scalar member fixture with an internal setter.</summary>
public sealed class AccessorVisibilityInternalSetter
{
    /// <summary>Gets or internally sets the scalar value.</summary>
    public string InternalSetterValue { get; internal set; } = string.Empty;
}

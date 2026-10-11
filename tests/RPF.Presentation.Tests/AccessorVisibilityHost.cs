// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A root object used to host a nested protected-setter fixture.</summary>
public sealed class AccessorVisibilityHost
{
    /// <summary>Gets or sets the nested child object.</summary>
    public AccessorVisibilityProtectedSetter? Child { get; set; }
}

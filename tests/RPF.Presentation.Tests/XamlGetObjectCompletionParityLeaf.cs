// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exposes a member whose markup extension observes its namespace scope.</summary>
public sealed class XamlGetObjectCompletionParityLeaf
{
    /// <summary>Gets or sets the namespaces observed inside the retrieved object.</summary>
    public string? Scope { get; set; }
}

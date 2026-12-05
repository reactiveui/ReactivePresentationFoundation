// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation;

/// <summary>Loads compiled component resources into an existing object.</summary>
public interface ICompiledComponentLoader
{
    /// <summary>Initializes a component from its compiled resource.</summary>
    /// <param name="component">The existing component.</param>
    /// <param name="resourceLocator">The resource URI.</param>
    [RequiresUnreferencedCode("Compiled markup names types, members and converters by string, so the application must keep what the markup uses.")]
    void LoadComponent(object component, Uri resourceLocator);
}

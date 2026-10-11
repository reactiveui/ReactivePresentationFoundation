// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>A minimal default-schema reader contract for generator verification.</summary>
/// <param name="instance">The object being read.</param>
public sealed class XamlObjectReader(object instance)
{
    /// <summary>Gets the object being read.</summary>
    public object Instance { get; } = instance;
}

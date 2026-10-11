// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Xaml;

namespace RPF.Baml;

/// <summary>Gives the built-in compiled writer factory access to the writer's root object context.</summary>
internal static class BamlCompiledRoot
{
    /// <summary>Preserves the component identity for the built-in compiled writer factory.</summary>
    /// <param name="writer">The independently constructed resource writer.</param>
    /// <param name="root">The original component root.</param>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetRootObjectContext")]
    internal static extern void Set(XamlObjectWriter writer, object root);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF;

/// <summary>Registers a constructed type for opt-in XAML schema type lookup.</summary>
/// <typeparam name="T">The exact closed generic or array type.</typeparam>
public static class XamlSchemaTypeRegistration<T>
{
    /// <summary>Registers the type, its generic arguments and their intermediate array shapes.</summary>
    public static void Register() => XamlSchemaTypeRegistry.Register(typeof(T));
}

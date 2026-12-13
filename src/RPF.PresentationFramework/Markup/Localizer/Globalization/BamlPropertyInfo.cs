// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Globalization;

/// <summary>A property that WPF's BAML writer found for a name: where it is declared, its type and the member that describes it.</summary>
/// <param name="DeclaringType">The type that declares the property, or the owner of a dependency property.</param>
/// <param name="PropertyType">The type of the value of the property.</param>
/// <param name="Member">The dependency property or the CLR property.</param>
internal readonly record struct BamlPropertyInfo(Type DeclaringType, Type PropertyType, object Member);

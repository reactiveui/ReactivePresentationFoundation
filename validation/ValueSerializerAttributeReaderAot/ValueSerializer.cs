// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace System.Windows.Markup;

/// <summary>Provides the discovery shape needed to test generated registrations in isolation.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1432", Justification = "The WPF serializer is an instance type returned by this API.")]
public sealed class ValueSerializer
{
    /// <summary>Reads current attributes through the production registry.</summary>
    /// <param name="type">The value type.</param>
    /// <returns>A marker when attributes exist.</returns>
    public static ValueSerializer? GetSerializerFor(Type type) => XamlValueSerializerRegistry.GetValueAttributes(type).Count == 0 ? null : new();
}

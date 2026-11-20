// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace SerializerContext;

/// <summary>Supplies a typed-key dictionary for XAML serialization.</summary>
public sealed class DictionaryEnvelope
{
    /// <summary>Gets the keyed sample values.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Dictionary<int, string> Items { get; } = [];
}

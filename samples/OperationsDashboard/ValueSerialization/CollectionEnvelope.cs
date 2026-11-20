// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;

namespace SerializerContext;

/// <summary>Supplies a writable collection with a null default for XAML serialization.</summary>
public sealed class CollectionEnvelope
{
    /// <summary>Gets or sets the sample items.</summary>
    [DefaultValue(null)]
    public ArrayList? Items { get; set; }
}

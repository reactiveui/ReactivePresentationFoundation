// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.ValueSerializerAot.ExternalTypes;

/// <summary>Isolates reentrant provider checks from other converter targets.</summary>
[TypeConverter(typeof(ExternalConverter))]
public sealed class ExternalReentrantValue
{
    /// <summary>Gets or sets a representative value.</summary>
    public string Text { get; set; } = string.Empty;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.ValueSerializerAot.ExternalTypes;

/// <summary>Value whose serializer is adapted from an external converter.</summary>
[TypeConverter(typeof(ExternalConverter))]
public sealed class ExternalConvertible
{
    /// <summary>Gets or sets a representative value.</summary>
    public string Text { get; set; } = string.Empty;
}

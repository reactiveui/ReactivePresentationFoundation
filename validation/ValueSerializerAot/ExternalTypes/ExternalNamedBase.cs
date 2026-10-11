// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.ValueSerializerAot.ExternalTypes;

/// <summary>Provides string-valued serializer metadata from an assembly without the generator.</summary>
[ValueSerializer("RPF.ValueSerializerAot.ExternalTypes.ExternalNamedSerializer, ExternalTypes, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null")]
public class ExternalNamedBase
{
    /// <summary>Gets or sets a representative value.</summary>
    public int Value { get; set; }
}

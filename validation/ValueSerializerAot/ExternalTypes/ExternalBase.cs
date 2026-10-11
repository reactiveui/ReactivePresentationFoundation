// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.ValueSerializerAot.ExternalTypes;

/// <summary>Provides inherited serializer metadata without running the registration generator.</summary>
[ValueSerializer(typeof(ExternalSerializer))]
public class ExternalBase
{
    /// <summary>Gets or sets a representative value.</summary>
    public int Value { get; set; }
}

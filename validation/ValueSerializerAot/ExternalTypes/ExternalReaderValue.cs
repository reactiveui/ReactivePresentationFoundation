// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.ValueSerializerAot.ExternalTypes;

/// <summary>A value whose serializer metadata is supplied without broad type registration.</summary>
public sealed class ExternalReaderValue
{
    /// <summary>Gets or sets the sample value.</summary>
    public int Value { get; set; }
}

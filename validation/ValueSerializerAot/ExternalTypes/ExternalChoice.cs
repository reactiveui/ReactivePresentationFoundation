// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.ValueSerializerAot.ExternalTypes;

/// <summary>Exercises a custom enum converter declared outside the consumer.</summary>
[TypeConverter(typeof(ExternalChoiceConverter))]
public enum ExternalChoice
{
    /// <summary>The first value.</summary>
    First,
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace NullableRegistration.ExternalTypes;

/// <summary>A key discovered through a dictionary declaration in another assembly.</summary>
/// <param name="Value">The converted number.</param>
[TypeConverter(typeof(DictionaryKeyConverter))]
public readonly record struct DictionaryKey(int Value);

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using NullableRegistration.ExternalTypes;

namespace RPF.Validation;

/// <summary>Uses external conversion types through nullable and nested dictionary declarations.</summary>
public sealed class NullableConsumer
{
    /// <summary>Gets or sets the parse-only value.</summary>
    public ParsedValue? Parsed { get; set; }

    /// <summary>Gets or sets the converter-only value.</summary>
    public ConvertedValue? Converted { get; set; }

    /// <summary>Gets the nested dictionaries whose key is declared only in another assembly.</summary>
    public List<Dictionary<DictionaryKey, string>> Dictionaries { get; } = [];
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace SerializerContext;

/// <summary>Supplies string-named converter metadata for the serialization showcase.</summary>
[TypeConverter(ConverterName)]
public sealed class NamedConverterExample
{
    /// <summary>The exact type name stored in the type and member attributes.</summary>
    public const string ConverterName = "SerializerContext.ShowcaseStringConverter, OperationsDashboard.App";

    /// <summary>Gets or sets a value with the same named converter.</summary>
    [TypeConverter(ConverterName)]
    public string Value { get; set; } = string.Empty;
}

/// <summary>A converter used by the named metadata example.</summary>
public sealed class ShowcaseStringConverter : StringConverter;

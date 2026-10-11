// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.Windows.Markup;

namespace MS.Internal.Serialization;

/// <summary>Preserves string values in schema serialization.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "XamlValueConverter instantiates this canonical internal converter through reflection.")]
internal sealed class StringValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) => value;

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) => (string)value;
}

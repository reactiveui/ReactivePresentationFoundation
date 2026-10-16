// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable

/// <summary>Serializes mouse actions as text using their current type converter.</summary>
public class MouseActionValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is MouseAction action && MouseActionConverter.IsDefinedMouseAction(action);

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) => TypeDescriptor.GetConverter(typeof(MouseAction)).ConvertFromString(value);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) => TypeDescriptor.GetConverter(typeof(MouseAction)).ConvertToInvariantString(value);
}

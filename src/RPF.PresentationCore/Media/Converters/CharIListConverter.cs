// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media.Converters;

#nullable disable annotations
/// <summary>Converts character lists to and from concatenated UTF-16 text.</summary>
public sealed class CharIListConverter : BaseIListConverter
{
    /// <inheritdoc/>
    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value) => value.ToCharArray();

    /// <inheritdoc/>
    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is not IList<char> list)
        {
            throw GetConvertToException(value, destinationType);
        }

        var characters = new char[list.Count];
        list.CopyTo(characters, 0);
        return new string(characters);
    }
}

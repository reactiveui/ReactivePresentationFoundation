// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Specifies whether XAML serialization preserves expressions or writes their values.</summary>
public enum XamlWriterMode
{
    /// <summary>Preserves expressions during serialization.</summary>
    Expression = 0,

    /// <summary>Writes the evaluated values of expressions.</summary>
    Value = 1,
}

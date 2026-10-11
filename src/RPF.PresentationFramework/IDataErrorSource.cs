// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Gives <see cref="Controls.DataErrorValidationRule"/> the source item and property of a binding expression that is not a <see cref="BindingExpression"/>.</summary>
internal interface IDataErrorSource
{
    /// <summary>Gets the source object the expression reads, or null.</summary>
    object? DataErrorSourceItem { get; }

    /// <summary>Gets the name of the source property the expression reads, or null.</summary>
    string? DataErrorSourcePropertyName { get; }
}

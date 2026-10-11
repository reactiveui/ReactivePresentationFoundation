// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Defines a template that produces an item container.</summary>
[DictionaryKeyProperty("ItemContainerTemplateKey")]
public class ItemContainerTemplate : DataTemplate
{
    /// <summary>Gets the implicit resource key for the template's data type.</summary>
    public object ItemContainerTemplateKey => DataType is null ? null : new ItemContainerTemplateKey(DataType);
}

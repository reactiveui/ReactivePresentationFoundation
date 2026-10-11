// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Identifies an item container template resource by its data type or XML element name.</summary>
public class ItemContainerTemplateKey : TemplateKey
{
    /// <summary>Initializes a new instance of the <see cref="ItemContainerTemplateKey"/> class.</summary>
    /// <remarks>The data type must be specified during initialization.</remarks>
    public ItemContainerTemplateKey()
        : base(TemplateType.TableTemplate)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ItemContainerTemplateKey"/> class for a data type.</summary>
    /// <param name="dataType">A type or an XML element name.</param>
    public ItemContainerTemplateKey(object dataType)
        : base(TemplateType.TableTemplate, dataType)
    {
    }
}

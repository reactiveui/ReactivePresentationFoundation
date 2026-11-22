// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/HeaderedContentControl.cs.

namespace System.Windows.Controls;

/// <summary>Preparation of a headered content control as the container of a data item.</summary>
public partial class HeaderedContentControl
{
    /// <summary>Stores whether the header was assigned from the represented item.</summary>
    private bool _headerIsItem;

    /// <summary>Stores the header template assigned from the items control.</summary>
    private DataTemplate? _preparedHeaderTemplate;

    /// <summary>Stores the header template selector assigned from the items control.</summary>
    private DataTemplateSelector? _preparedHeaderTemplateSelector;

    /// <summary>Prepares this control as the container of an item: the item becomes the content, and the header unless it is a visual or a header was set.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="itemTemplate">The item template of the items control.</param>
    /// <param name="itemTemplateSelector">The item template selector of the items control.</param>
    /// <param name="itemStringFormat">The item string format of the items control.</param>
    internal void PrepareHeaderedContentControl(object item, DataTemplate? itemTemplate, DataTemplateSelector? itemTemplateSelector, string? itemStringFormat)
    {
        if (ReferenceEquals(item, this))
        {
            return;
        }

        PrepareItemContent(item, null, null);

        // Visuals cannot be placed in both the header and the content, but data can.
        if (item is not Visual && (_headerIsItem || !HasNonDefaultValueSource(HeaderProperty)))
        {
            Header = item;
            _headerIsItem = true;
        }

        if (itemTemplate is not null)
        {
            SetValue(HeaderTemplateProperty, itemTemplate);
            _preparedHeaderTemplate = itemTemplate;
        }

        if (itemTemplateSelector is not null)
        {
            SetValue(HeaderTemplateSelectorProperty, itemTemplateSelector);
            _preparedHeaderTemplateSelector = itemTemplateSelector;
        }

        if (itemStringFormat is null)
        {
            return;
        }

        SetValue(HeaderStringFormatProperty, itemStringFormat);
    }

    /// <summary>Undoes what <see cref="PrepareHeaderedContentControl"/> assigned.</summary>
    /// <param name="item">The represented item.</param>
    internal void ClearHeaderedContentControl(object item)
    {
        if (ReferenceEquals(item, this))
        {
            return;
        }

        ClearItemContent();
        if (_headerIsItem)
        {
            ClearValue(HeaderProperty);
            _headerIsItem = false;
        }

        if (_preparedHeaderTemplate is not null && ReferenceEquals(HeaderTemplate, _preparedHeaderTemplate))
        {
            ClearValue(HeaderTemplateProperty);
        }

        if (_preparedHeaderTemplateSelector is not null && ReferenceEquals(HeaderTemplateSelector, _preparedHeaderTemplateSelector))
        {
            ClearValue(HeaderTemplateSelectorProperty);
        }

        _preparedHeaderTemplate = null;
        _preparedHeaderTemplateSelector = null;
    }
}

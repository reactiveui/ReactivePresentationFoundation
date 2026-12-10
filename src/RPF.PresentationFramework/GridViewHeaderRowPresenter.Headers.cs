// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewHeaderRowPresenter.cs.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Creates, removes and updates the headers of <see cref="GridViewHeaderRowPresenter"/>.</summary>
public partial class GridViewHeaderRowPresenter
{
    /// <summary>Stores the blue channel of the color of the indicator.</summary>
    private const byte IndicatorBlue = 0x80;

    /// <summary>Stores the width of the indicator.</summary>
    private const double IndicatorWidth = 2.0;

    /// <summary>Stores the scroll viewer that shows the presenter and clips it, which follows the one of the rows.</summary>
    private ScrollViewer? _headerSV;

    /// <summary>Stores the scroll viewer of the list view, which the one that shows the presenter follows.</summary>
    private ScrollViewer? _mainSV;

    /// <summary>Stores the items control that shows the presenter.</summary>
    private ItemsControl? _itemsControl;

    /// <summary>Gives the floating header the template and the template selector that the dragged header has itself.</summary>
    /// <param name="floating">The floating header.</param>
    /// <param name="srcHeader">The header that is dragged.</param>
    private static void CopyLocalContentTemplates(GridViewColumnHeader floating, GridViewColumnHeader srcHeader)
    {
        if (HasLocalValue(srcHeader, ContentControl.ContentTemplateProperty))
        {
            floating.ContentTemplate = srcHeader.ContentTemplate;
        }

        if (!HasLocalValue(srcHeader, ContentControl.ContentTemplateSelectorProperty))
        {
            return;
        }

        floating.ContentTemplateSelector = srcHeader.ContentTemplateSelector;
    }

    /// <summary>Determines whether a property of an element has a local value that is not null.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns>True when the local value is set and not null.</returns>
    private static bool HasLocalValue(DependencyObject element, DependencyProperty property) =>
        element.ReadLocalValue(property) is { } value && !ReferenceEquals(value, DependencyProperty.UnsetValue);

    /// <summary>Makes the padding header: the header that fills the width after the last column.</summary>
    private void AddPaddingColumnHeader()
    {
        var paddingHeader = new GridViewColumnHeader { IsInternalGenerated = true };
        paddingHeader.SetValue(GridViewColumnHeader.RolePropertyKey, GridViewColumnHeaderRole.Padding);
        paddingHeader.Content = null;
        paddingHeader.ContentTemplate = null;
        paddingHeader.ContentTemplateSelector = null;
        paddingHeader.MinWidth = 0;
        paddingHeader.Padding = new(0.0);
        paddingHeader.Width = double.NaN;
        paddingHeader.HorizontalAlignment = HorizontalAlignment.Stretch;
        paddingHeader.Focusable = false;
        _ = InternalChildren.AddInternal(paddingHeader);
        _paddingHeader = paddingHeader;
    }

    /// <summary>Makes the indicator that marks where a dragged header will drop.</summary>
    private void AddIndicator()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        var indicator = new Separator { Visibility = Visibility.Hidden, Margin = new(0), Width = IndicatorWidth };
        FrameworkElementFactory border = new(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0, 0, IndicatorBlue)));
        ControlTemplate template = new(typeof(Separator)) { VisualTree = border };
        template.Seal();
        indicator.Template = template;
        _ = InternalChildren.AddInternal(indicator);
        _indicator = indicator;
    }

    /// <summary>Makes the floating header that follows the pointer while a header is dragged.</summary>
    /// <param name="srcHeader">The header that is dragged, or null before a drag.</param>
    /// <remarks>
    /// The floating header has the type of the dragged header, as in WPF. A derived type is created with its public parameterless constructor, through
    /// reflection or, when reflection is off, through <see cref="RPF.GridViewColumnHeaderTypeRegistry"/>. A derived type that is not registered
    /// then gets a <see cref="GridViewColumnHeader"/> that takes the default style key of the dragged header, which is additive.
    /// </remarks>
    private void AddFloatingHeader(GridViewColumnHeader? srcHeader)
    {
        var header = RPF.GridViewColumnHeaderTypeRegistry.Create(srcHeader?.GetType() ?? typeof(GridViewColumnHeader));
        if (header is null)
        {
            header = new();
            header.DefaultStyleKey = srcHeader!.DefaultStyleKey;
        }

        header.IsInternalGenerated = true;
        header.Visibility = Visibility.Hidden;
        header.SetValue(GridViewColumnHeader.RolePropertyKey, GridViewColumnHeaderRole.Floating);
        _ = InternalChildren.AddInternal(header);
        _floatingHeader = header;
    }

    /// <summary>Makes the floating header look like the header that is dragged.</summary>
    /// <param name="srcHeader">The header that is dragged.</param>
    private void UpdateFloatingHeader(GridViewColumnHeader srcHeader)
    {
        var floating = _floatingHeader!;
        floating.Style = srcHeader.Style;
        floating.FloatSourceHeader = srcHeader;
        floating.Width = srcHeader.ActualWidth;
        floating.Height = srcHeader.ActualHeight;
        floating.SetValue(GridViewColumnHeader.ColumnPropertyKey, srcHeader.Column);
        floating.Visibility = Visibility.Hidden;
        floating.MinWidth = srcHeader.MinWidth;
        floating.MinHeight = srcHeader.MinHeight;
        CopyLocalContentTemplates(floating, srcHeader);
        if (srcHeader.Content is Visual)
        {
            return;
        }

        floating.Content = srcHeader.Content;
    }

    /// <summary>Creates the header container of a column and inserts it.</summary>
    /// <param name="column">The column.</param>
    /// <param name="index">The index in the children.</param>
    /// <returns>The header.</returns>
    private GridViewColumnHeader CreateAndInsertHeader(GridViewColumn column, int index)
    {
        var headerContainer = column.Header as GridViewColumnHeader;
        if (column.Header is Visual headerAsVisual && VisualTreeHelper.GetParent(headerAsVisual) is Visual parent)
        {
            if (headerContainer is not null)
            {
                (parent as GridViewHeaderRowPresenter)?.InternalChildren.RemoveInternal(headerContainer);
            }
            else
            {
                (parent as GridViewColumnHeader)?.ClearValue(ContentControl.ContentProperty);
            }
        }

        headerContainer ??= new GridViewColumnHeader { IsInternalGenerated = true };
        headerContainer.SetValue(GridViewColumnHeader.ColumnPropertyKey, column);
        HookupItemsControlKeyboardEvent(headerContainer);
        InternalChildren.InsertInternal(index, headerContainer);
        UpdateHeader(headerContainer);
        _columnHeadersValid = false;
        return headerContainer;
    }

    /// <summary>Removes a header.</summary>
    /// <param name="header">The header, or null to remove the child at <paramref name="index"/>.</param>
    /// <param name="index">The index of the child when no header is given.</param>
    private void RemoveHeader(GridViewColumnHeader? header, int index)
    {
        _columnHeadersValid = false;
        if (header is not null)
        {
            InternalChildren.RemoveInternal(header);
        }
        else
        {
            header = (GridViewColumnHeader)InternalChildren[index];
            InternalChildren.RemoveAtInternal(index);
        }

        UnhookItemsControlKeyboardEvent(header);
    }

    /// <summary>Moves the header of a column that moved.</summary>
    /// <param name="e">The change data.</param>
    private void MoveHeader(GridViewColumnCollectionChangedEventArgs e)
    {
        var children = InternalChildren;
        var start = GetVisualIndex(e.OldStartingIndex);
        var end = GetVisualIndex(e.NewStartingIndex);
        _columnHeadersValid = false;
        var moved = (GridViewColumnHeader)children[start];
        children.RemoveAtInternal(start);
        children.InsertInternal(end, moved);
    }

    /// <summary>Replaces the header of a column that was replaced.</summary>
    /// <param name="e">The change data.</param>
    private void ReplaceHeader(GridViewColumnCollectionChangedEventArgs e)
    {
        var index = GetVisualIndex(e.OldStartingIndex);
        RemoveHeader(null, index);
        _ = CreateAndInsertHeader((GridViewColumn)e.NewItems![0]!, index);
    }

    /// <summary>Removes the headers of the columns that were cleared.</summary>
    /// <param name="count">The number of headers to remove, starting after the padding header.</param>
    private void RemoveHeaders(int count)
    {
        for (var i = 0; i < count; i++)
        {
            RemoveHeader(null, 1);
        }
    }

    /// <summary>Replaces the header of a column when the application changed <see cref="GridViewColumn.Header"/>.</summary>
    /// <param name="column">The column.</param>
    /// <param name="header">The header that shows the column now.</param>
    private void OnColumnHeaderChanged(GridViewColumn column, GridViewColumnHeader header)
    {
        if (!header.IsInternalGenerated || column.Header is GridViewColumnHeader)
        {
            var index = InternalChildren.IndexOf(header);
            RemoveHeader(header, -1);
            _ = CreateAndInsertHeader(column, index);
            BuildHeaderLinks();
            return;
        }

        UpdateHeaderContent(header);
    }

    /// <summary>Finds the scroll viewers and the items control that the presenter follows, and attaches to their events.</summary>
    private void RenewEvents()
    {
        RenewScrollViewers();
        var oldIC = _itemsControl;
        _itemsControl = FindItemsControlThroughTemplatedParent();
        if (!ReferenceEquals(oldIC, _itemsControl))
        {
            oldIC?.KeyDown -= OnColumnHeadersPresenterKeyDown;
            _itemsControl?.KeyDown += OnColumnHeadersPresenterKeyDown;
        }

        if (_itemsControl is not ListView { View: GridView view })
        {
            return;
        }

        view.HeaderRowPresenter = this;
    }

    /// <summary>Finds the scroll viewers that the presenter follows, and attaches to their scroll events.</summary>
    private void RenewScrollViewers()
    {
        var oldHeaderSV = _headerSV;
        _headerSV = Parent as ScrollViewer;
        if (!ReferenceEquals(oldHeaderSV, _headerSV))
        {
            oldHeaderSV?.ScrollChanged -= OnHeaderScrollChanged;
            _headerSV?.ScrollChanged += OnHeaderScrollChanged;
        }

        var oldSV = _mainSV;
        _mainSV = TemplatedParent as ScrollViewer;
        if (ReferenceEquals(oldSV, _mainSV))
        {
            return;
        }

        oldSV?.ScrollChanged -= OnMasterScrollChanged;
        _mainSV?.ScrollChanged += OnMasterScrollChanged;
    }

    /// <summary>Finds the items control whose template contains the presenter.</summary>
    /// <returns>The items control, or null.</returns>
    private ItemsControl? FindItemsControlThroughTemplatedParent()
    {
        var element = TemplatedParent as FrameworkElement;
        while (element is not null)
        {
            if (element is ItemsControl itemsControl)
            {
                return itemsControl;
            }

            element = element.TemplatedParent as FrameworkElement;
        }

        return null;
    }

    /// <summary>Makes the escape key of the items control cancel the resize of the column of a header.</summary>
    /// <param name="header">The header.</param>
    private void HookupItemsControlKeyboardEvent(GridViewColumnHeader header) => _itemsControl?.KeyDown += header.OnColumnHeaderKeyDown;

    /// <summary>Stops the escape key of the items control from canceling the resize of the column of a header.</summary>
    /// <param name="header">The header.</param>
    private void UnhookItemsControlKeyboardEvent(GridViewColumnHeader header) => _itemsControl?.KeyDown -= header.OnColumnHeaderKeyDown;

    /// <summary>Scrolls the header row when the rows scroll horizontally.</summary>
    /// <param name="sender">The scroll viewer of the list view.</param>
    /// <param name="e">The event data.</param>
    private void OnMasterScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_headerSV is null || !ReferenceEquals(_mainSV, e.OriginalSource))
        {
            return;
        }

        _headerSV.ScrollToHorizontalOffset(e.HorizontalOffset);
    }

    /// <summary>Scrolls the rows when the header row scrolls horizontally.</summary>
    /// <param name="sender">The scroll viewer of the header row.</param>
    /// <param name="e">The event data.</param>
    private void OnHeaderScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_mainSV is null || !ReferenceEquals(_headerSV, e.OriginalSource))
        {
            return;
        }

        _mainSV.ScrollToHorizontalOffset(e.HorizontalOffset);
    }

    /// <summary>Gives a header its content and its presenter-controlled properties.</summary>
    /// <param name="header">The header.</param>
    private void UpdateHeader(GridViewColumnHeader header)
    {
        UpdateHeaderContent(header);
        for (var i = 0; i < ViewProperties.Length; i++)
        {
            UpdateHeaderProperty(header, HeaderProperties[i], ColumnProperties[i], ViewProperties[i]);
        }
    }

    /// <summary>Gives a generated header the header of its column as content.</summary>
    /// <param name="header">The header.</param>
    private void UpdateHeaderContent(GridViewColumnHeader header)
    {
        if (!header.IsInternalGenerated || header.Column is not { } column)
        {
            return;
        }

        if (column.Header is null)
        {
            header.ClearValue(ContentControl.ContentProperty);
            return;
        }

        header.Content = column.Header;
    }

    /// <summary>Gives the padding header the style, the context menu and the tool tip of the headers.</summary>
    /// <param name="header">The padding header.</param>
    private void UpdatePaddingHeader(GridViewColumnHeader header)
    {
        UpdateHeaderProperty(header, ColumnHeaderContainerStyleProperty);
        UpdateHeaderProperty(header, ColumnHeaderContextMenuProperty);
        UpdateHeaderProperty(header, ColumnHeaderToolTipProperty);
    }

    /// <summary>Applies a changed property of the presenter to the headers it concerns.</summary>
    /// <param name="dp">The property of the presenter.</param>
    private void UpdateAllHeaders(DependencyProperty dp)
    {
        GetMatchingDependencyProperties(dp, out var viewProperty, out var columnProperty, out var headerProperty);
        if (viewProperty is null || headerProperty is null)
        {
            return;
        }

        var start = dp == ColumnHeaderTemplateProperty || dp == ColumnHeaderTemplateSelectorProperty || dp == ColumnHeaderStringFormatProperty ? FirstPropertyOfTheContent : 0;
        var children = InternalChildren;
        for (var i = start; i <= children.Count - SpecialChildren; i++)
        {
            if (children[i] is GridViewColumnHeader header)
            {
                UpdateHeaderProperty(header, headerProperty, columnProperty, viewProperty);
            }
        }
    }

    /// <summary>Gives a header the value of its column, or else the value of the presenter, for one property.</summary>
    /// <param name="header">The header to update.</param>
    /// <param name="targetDP">The property of the header.</param>
    /// <param name="columnProperty">The property of the column that is the first source, or null.</param>
    /// <param name="viewProperty">The property of the presenter that is the second source.</param>
    private void UpdateHeaderProperty(GridViewColumnHeader header, DependencyProperty targetDP, DependencyProperty? columnProperty, DependencyProperty viewProperty)
    {
        if (viewProperty == ColumnHeaderContainerStyleProperty
            && header.Role == GridViewColumnHeaderRole.Padding
            && ColumnHeaderContainerStyle is { } style
            && !style.TargetType.IsAssignableFrom(typeof(GridViewColumnHeader)))
        {
            header.Style = null;
            return;
        }

        object? value = null;
        if (header.Column is { } column && columnProperty is not null)
        {
            value = column.GetValue(columnProperty);
        }

        value ??= GetValue(viewProperty);
        header.UpdateProperty(targetDP, value);
    }
}

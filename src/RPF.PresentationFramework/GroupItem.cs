// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;

namespace System.Windows.Controls;

/// <summary>Forms the root of the visual subtree generated for a collection view group.</summary>
public partial class GroupItem : ContentControl
{
    /// <summary>Stores the composed header presenter.</summary>
    private readonly ContentPresenter _header = new();

    /// <summary>Stores the nested group and leaf containers.</summary>
    private readonly VirtualizingStackPanel _items = new();

    /// <summary>Stores the header template assigned by group preparation.</summary>
    private DataTemplate? _preparedHeaderTemplate;

    /// <summary>Stores the header selector assigned by group preparation.</summary>
    private DataTemplateSelector? _preparedHeaderTemplateSelector;

    /// <summary>Stores the header format assigned by group preparation.</summary>
    private string? _preparedHeaderStringFormat;

    /// <summary>Initializes static members of the <see cref="GroupItem"/> class: the type is the default style key, as in WPF.</summary>
    static GroupItem() => DefaultStyleKeyProperty.OverrideMetadata(typeof(GroupItem), new FrameworkPropertyMetadata(typeof(GroupItem)));

    /// <summary>Initializes a new instance of the <see cref="GroupItem"/> class.</summary>
    public GroupItem()
    {
        UsesComposedContent = true;
        Focusable = false;
        AddChildVisual(_header);
        AddChildVisual(_items);
    }

    /// <summary>Gets the generated group item host.</summary>
    internal VirtualizingStackPanel ItemsHost => _items;

    /// <summary>Gets or sets the items control that owns the generated group.</summary>
    internal ItemsControl? Owner
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            _items.RegisterGeneratedItemsHost(value);
            _items.GroupOwner = this;
        }
    }

    /// <inheritdoc/>
    internal override void RefreshContentVisual(ulong version)
    {
        base.RefreshContentVisual(version);
        if (version != ContentPresentationVersion)
        {
            return;
        }

        RefreshHeader();
    }

    /// <summary>Transfers the nested item host into a group control template.</summary>
    /// <param name="presenter">The active group items presenter.</param>
    internal void TransferItemPresentation(ItemsPresenter presenter)
    {
        if (ReferenceEquals(_items.ParentVisual, presenter))
        {
            return;
        }

        if (_items.ParentVisual is ItemsPresenter previous)
        {
            previous.DetachItemHost(_items);
        }
        else
        {
            RemoveChildVisual(_items);
        }

        presenter.AttachItemHost(_items);
    }

    /// <summary>Returns the nested item host after a group template retires.</summary>
    /// <param name="presenter">The retiring group items presenter.</param>
    internal void ReleaseItemPresentation(ItemsPresenter presenter)
    {
        presenter.DetachItemHost(_items);
        if (Template is not null || _items.ParentVisual is not null)
        {
            return;
        }

        AddChildVisual(_items);
    }

    /// <inheritdoc/>
    internal override bool PrepareSpecializedTemplateChild(FrameworkElement element)
    {
        if (element is not ItemsPresenter presenter)
        {
            return false;
        }

        presenter.SetTemplateOwner(this);
        return true;
    }

    /// <inheritdoc/>
    internal override void ReleaseSpecializedTemplateChild(FrameworkElement element) =>
        (element as ItemsPresenter)?.ClearTemplateOwner(this);

    /// <summary>Applies the group header presentation independently of leaf item templates.</summary>
    /// <param name="group">The represented group.</param>
    /// <param name="style">The selected group style.</param>
    internal void Prepare(Data.CollectionViewGroup group, GroupStyle style)
    {
        DataContext = group;
        Content = group;
        Style = style.ContainerStyle ?? style.ContainerStyleSelector?.SelectStyle(group, this);
        ClearPreparedHeaderValues();
        PrepareHeaderTemplate(style.HeaderTemplate);
        PrepareHeaderTemplateSelector(style.HeaderTemplateSelector);
        PrepareHeaderStringFormat(style.HeaderStringFormat);

        _header.ContentTemplate = ContentTemplate;
        _header.ContentTemplateSelector = ContentTemplateSelector;
        _header.ContentStringFormat = ContentStringFormat;
        _header.Content = ContentTemplate is null && ContentTemplateSelector is null ? group.Name : group;
    }

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureControlContent(availableSize);
        }

        var horizontal = Padding.Left + Padding.Right;
        var vertical = Padding.Top + Padding.Bottom;
        var inner = new Size(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical));
        _header.Measure(inner);
        _items.Measure(new(inner.Width, Math.Max(0, inner.Height - _header.DesiredSize.Height)));
        return new(Math.Max(_header.DesiredSize.Width, _items.DesiredSize.Width) + horizontal, _header.DesiredSize.Height + _items.DesiredSize.Height + vertical);
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        var width = Math.Max(0, finalSize.Width - Padding.Left - Padding.Right);
        var height = Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom);
        var headerHeight = Math.Min(height, _header.DesiredSize.Height);
        _header.Arrange(new(Padding.Left, Padding.Top, width, headerHeight));
        _items.Arrange(new(Padding.Left, Padding.Top + headerHeight, width, Math.Max(0, height - headerHeight)));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new GroupItemAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ContentTemplateProperty || e.Property == ContentTemplateSelectorProperty || e.Property == ContentStringFormatProperty)
        {
            RefreshHeader();
        }

        if (e.Property != TemplateProperty)
        {
            return;
        }

        if (Template is not null)
        {
            RemoveChildVisual(_header);
            RemoveChildVisual(_items);
        }
        else
        {
            if (_header.ParentVisual is null)
            {
                AddChildVisual(_header);
            }

            if (_items.ParentVisual is null)
            {
                AddChildVisual(_items);
            }
        }
    }

    /// <summary>Refreshes the public content contract of a standalone or generated group container.</summary>
    private void RefreshHeader()
    {
        _header.ContentTemplate = ContentTemplate;
        _header.ContentTemplateSelector = ContentTemplateSelector;
        _header.ContentStringFormat = ContentStringFormat;
        _header.Content = ContentTemplate is null && ContentTemplateSelector is null && Content is Data.CollectionViewGroup group ? group.Name : Content;
    }

    /// <summary>Removes only values written by the previous group preparation.</summary>
    private void ClearPreparedHeaderValues()
    {
        if (_preparedHeaderTemplate is not null && ReferenceEquals(ContentTemplate, _preparedHeaderTemplate))
        {
            ClearValue(ContentTemplateProperty);
        }

        if (_preparedHeaderTemplateSelector is not null && ReferenceEquals(ContentTemplateSelector, _preparedHeaderTemplateSelector))
        {
            ClearValue(ContentTemplateSelectorProperty);
        }

        if (_preparedHeaderStringFormat is not null && Equals(ContentStringFormat, _preparedHeaderStringFormat))
        {
            ClearValue(ContentStringFormatProperty);
        }

        _preparedHeaderTemplate = null;
        _preparedHeaderTemplateSelector = null;
        _preparedHeaderStringFormat = null;
    }

    /// <summary>Applies a generator-owned header template only over the default value.</summary>
    /// <param name="template">The group header template.</param>
    private void PrepareHeaderTemplate(DataTemplate? template)
    {
        if (template is null || HasValueAboveInheritance(ContentTemplateProperty))
        {
            return;
        }

        ContentTemplate = template;
        _preparedHeaderTemplate = template;
    }

    /// <summary>Applies a generator-owned header selector only over the default value.</summary>
    /// <param name="selector">The group header selector.</param>
    private void PrepareHeaderTemplateSelector(DataTemplateSelector? selector)
    {
        if (selector is null || HasValueAboveInheritance(ContentTemplateSelectorProperty))
        {
            return;
        }

        ContentTemplateSelector = selector;
        _preparedHeaderTemplateSelector = selector;
    }

    /// <summary>Applies a generator-owned header format only over the default value.</summary>
    /// <param name="format">The group header format.</param>
    private void PrepareHeaderStringFormat(string? format)
    {
        if (format is null || HasValueAboveInheritance(ContentStringFormatProperty))
        {
            return;
        }

        ContentStringFormat = format;
        _preparedHeaderStringFormat = format;
    }
}

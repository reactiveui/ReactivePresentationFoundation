// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Displays items in a vertical stack using optional data templates.</summary>
public class ItemsControl : Control
{
    /// <summary>Identifies the source collection.</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(ItemsControl));

    /// <summary>Identifies the item template.</summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(ItemsControl));

    /// <summary>Stores the item visual host.</summary>
    private readonly StackPanel _itemsHost = new();

    /// <summary>Stores the collection notification handler.</summary>
    private readonly NotifyCollectionChangedEventHandler _collectionChanged;

    /// <summary>Stores whether item visuals need rebuilding.</summary>
    private bool _itemsDirty = true;

    /// <summary>Initializes a new instance of the <see cref="ItemsControl"/> class.</summary>
    public ItemsControl()
    {
        Items = new(VerifyAccess);
        _collectionChanged = (_, _) => InvalidateItems();
        Items.CollectionChanged += _collectionChanged;
        AddChildVisual(_itemsHost);
    }

    /// <summary>Gets the displayed item collection, including items from the assigned source.</summary>
    public ItemCollection Items { get; }

    /// <summary>Gets or sets the collection to display.</summary>
    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }

    /// <summary>Gets or sets the template used for each item.</summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }

    /// <summary>Measures the generated item containers.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (_itemsDirty)
        {
            _itemsHost.Children.Clear();
            foreach (var item in Items)
            {
                _itemsHost.Children.Add(new ContentPresenter { Content = item, ContentTemplate = ItemTemplate });
            }

            _itemsDirty = false;
        }

        _itemsHost.Measure(availableSize);
        return _itemsHost.DesiredSize;
    }

    /// <summary>Arranges the generated item containers.</summary>
    /// <param name="finalSize">The final size.</param>
    protected override void ArrangeCore(Size finalSize) => _itemsHost.Arrange(new(0, 0, finalSize.Width, finalSize.Height));

    /// <summary>Updates subscriptions when the item source changes.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property == ItemsSourceProperty)
        {
            Items.SetItemsSource(ItemsSource);
        }

        if (args.Property != ItemsSourceProperty && args.Property != ItemTemplateProperty)
        {
            return;
        }

        InvalidateItems();
    }

    /// <summary>Invalidates item layout and drawing.</summary>
    private void InvalidateItems()
    {
        VerifyAccess();
        _itemsDirty = true;
        InvalidateVisual();
    }
}

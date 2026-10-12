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

    /// <summary>Identifies the public member path displayed for each item.</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(nameof(DisplayMemberPath), typeof(string), typeof(ItemsControl), new(string.Empty));

    /// <summary>Identifies whether typed text searches the item collection.</summary>
    public static readonly DependencyProperty IsTextSearchEnabledProperty = DependencyProperty.Register(nameof(IsTextSearchEnabled), typeof(bool), typeof(ItemsControl), new(false));

    /// <summary>Identifies whether item text searches distinguish case.</summary>
    public static readonly DependencyProperty IsTextSearchCaseSensitiveProperty = DependencyProperty.Register(nameof(IsTextSearchCaseSensitive), typeof(bool), typeof(ItemsControl), new(false));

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

    /// <summary>Gets or sets the public member path used to display each item.</summary>
    public string DisplayMemberPath { get => (string?)GetValue(DisplayMemberPathProperty) ?? string.Empty; set => SetValue(DisplayMemberPathProperty, value); }

    /// <summary>Gets or sets whether typed text searches the item collection.</summary>
    public bool IsTextSearchEnabled { get => (bool)GetValue(IsTextSearchEnabledProperty)!; set => SetValue(IsTextSearchEnabledProperty, value); }

    /// <summary>Gets or sets whether item searches distinguish case.</summary>
    public bool IsTextSearchCaseSensitive { get => (bool)GetValue(IsTextSearchCaseSensitiveProperty)!; set => SetValue(IsTextSearchCaseSensitiveProperty, value); }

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
                var content = ItemTemplate is null && DisplayMemberPath.Length > 0
                    ? Primitives.Selector.ReadMemberPath(item, DisplayMemberPath)
                    : item;
                _itemsHost.Children.Add(new ContentPresenter { Content = content, ContentTemplate = ItemTemplate });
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

        if (args.Property != ItemsSourceProperty && args.Property != ItemTemplateProperty && args.Property != DisplayMemberPathProperty)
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
        InvalidateMeasure();
    }
}

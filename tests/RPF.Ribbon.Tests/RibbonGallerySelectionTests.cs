// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Data;
using Microsoft.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the selection, the highlight, the current item and the commands of the ribbon gallery.</summary>
public sealed class RibbonGallerySelectionTests
{
    /// <summary>The width of the gallery.</summary>
    private const double GalleryWidth = 190;

    /// <summary>The height of the gallery.</summary>
    private const double GalleryHeight = 400;

    /// <summary>The number of items of a category.</summary>
    private const int ItemCount = 3;

    /// <summary>The header of the first data category.</summary>
    private const string Recent = "Recent";

    /// <summary>The number of changes of the selection after two selections.</summary>
    private const int Pair = 2;

    /// <summary>The name of the property that holds the value of an item.</summary>
    private const string TagPath = nameof(FrameworkElement.Tag);

    /// <summary>The name of the property that tells whether an item is highlighted.</summary>
    private const string IsHighlighted = "IsHighlighted";

    /// <summary>The name of the property that tells whether a change of the selection is being made.</summary>
    private const string ShouldExecuteCommand = "ShouldExecuteCommand";

    /// <summary>Verifies selecting an item selects its container and the other way around, with the events of both.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectedItemSelectsItsContainer()
    {
        var (gallery, first, second) = CreateGallery();
        var changes = new List<(object? Old, object? New)>();
        gallery.SelectionChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        var selected = new List<object>();
        var unselected = new List<object>();
        second[1].Selected += (_, e) => selected.Add(e.OriginalSource);
        second[1].Unselected += (_, e) => unselected.Add(e.OriginalSource);

        gallery.SelectedItem = second[1];
        var afterSelect = (second[1].IsSelected, first[0].IsSelected, SelectedCount(gallery), gallery.SelectedValue);
        gallery.SelectedItem = first[0];
        var afterChange = (first[0].IsSelected, second[1].IsSelected, SelectedCount(gallery));

        await Assert.That(afterSelect).IsEqualTo((true, false, 1, second[1]));
        await Assert.That(afterChange).IsEqualTo((true, false, 1));
        await Assert.That(changes.Count).IsEqualTo(Pair);
        await Assert.That(changes[0].Old).IsNull();
        await Assert.That(changes[0].New).IsSameReferenceAs(second[1]);
        await Assert.That(changes[1].Old).IsSameReferenceAs(second[1]);
        await Assert.That(changes[1].New).IsSameReferenceAs(first[0]);
        await Assert.That(selected.Count).IsEqualTo(1);
        await Assert.That(unselected.Count).IsEqualTo(1);
    }

    /// <summary>Verifies an item that none of the categories has is not selected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemOutsideTheGalleryIsNotSelected()
    {
        var (gallery, first, _) = CreateGallery();
        gallery.SelectedItem = first[0];

        gallery.SelectedItem = new();

        await Assert.That(gallery.SelectedItem).IsSameReferenceAs(first[0]);
        await Assert.That(first[0].IsSelected).IsTrue();
    }

    /// <summary>Verifies selecting a container makes its item the selected item of the gallery, and unselecting the selected item clears the selection.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectedContainerIsTheSelectedItem()
    {
        var (gallery, first, second) = CreateGallery();
        var changes = 0;
        gallery.SelectionChanged += (_, _) => changes++;

        second[0].IsSelected = true;
        var selected = (gallery.SelectedItem, gallery.SelectedValue, SelectedCount(gallery));
        first[2].IsSelected = true;
        var moved = (gallery.SelectedItem, second[0].IsSelected, SelectedCount(gallery));
        gallery.SelectedItem = null;

        await Assert.That(selected).IsEqualTo((second[0], second[0], 1));
        await Assert.That(moved).IsEqualTo((first[2], false, 1));
        await Assert.That(gallery.SelectedItem).IsNull();
        await Assert.That(gallery.SelectedValue).IsNull();
        await Assert.That(first[2].IsSelected).IsFalse();
        await Assert.That(changes).IsEqualTo(Pair);
    }

    /// <summary>Verifies unselecting a container by its property unselects the container only: the selected item stays.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnselectingAContainerKeepsTheSelectedItem()
    {
        var (gallery, first, _) = CreateGallery();
        gallery.SelectedItem = first[1];

        first[1].IsSelected = false;

        await Assert.That(first[1].IsSelected).IsFalse();
        await Assert.That(SelectedCount(gallery)).IsEqualTo(0);
        await Assert.That(gallery.SelectedItem).IsSameReferenceAs(first[1]);
    }

    /// <summary>Verifies the selected value is read from the selected item with the path, and an item is selected by its value.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectedValueIsReadWithThePath()
    {
        var (gallery, first, second) = CreateGallery();
        gallery.SelectedValuePath = TagPath;

        gallery.SelectedItem = first[2];
        var fromItem = gallery.SelectedValue;
        gallery.SelectedValue = second[1].Tag;
        var fromValue = gallery.SelectedItem;
        gallery.SelectedValue = "unknown";
        var unknown = gallery.SelectedItem;

        await Assert.That(fromItem).IsEqualTo(first[2].Tag);
        await Assert.That(fromValue).IsSameReferenceAs(second[1]);
        await Assert.That(unknown).IsSameReferenceAs(second[1]);
    }

    /// <summary>Verifies an item is highlighted with its container, only one at a time, and the highlight is cleared with the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightedItemHighlightsItsContainer()
    {
        var (gallery, first, second) = CreateGallery();

        RibbonGalleryScene.Write(first[0], IsHighlighted, true);
        var one = (gallery.HighlightedItem, first[0].IsHighlighted);
        RibbonGalleryScene.Write(second[2], IsHighlighted, true);
        var two = (gallery.HighlightedItem, first[0].IsHighlighted, second[2].IsHighlighted);
        RibbonGalleryScene.Write(gallery, nameof(RibbonGallery.HighlightedItem), null!);

        await Assert.That(one).IsEqualTo((first[0], true));
        await Assert.That(two).IsEqualTo((second[2], false, true));
        await Assert.That(gallery.HighlightedItem).IsNull();
        await Assert.That(second[2].IsHighlighted).IsFalse();
    }

    /// <summary>Verifies the highlighted item can be set on the gallery and an item that is not there is not highlighted.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightCanBeSetOnTheGallery()
    {
        var (gallery, first, _) = CreateGallery();

        RibbonGalleryScene.Write(gallery, nameof(RibbonGallery.HighlightedItem), first[1]);
        var highlighted = first[1].IsHighlighted;
        RibbonGalleryScene.Write(gallery, nameof(RibbonGallery.HighlightedItem), new());

        await Assert.That(highlighted).IsTrue();
        await Assert.That(gallery.HighlightedItem).IsSameReferenceAs(first[1]);
    }

    /// <summary>Verifies the command runs with the selected item as its parameter when an item is selected, and not while the commands are off.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommandRunsWhenAnItemIsSelected()
    {
        var (gallery, first, second) = CreateGallery();
        var command = new CountingCommand();
        gallery.Command = command;

        gallery.SelectedItem = first[1];
        var executed = (command.Executions, command.LastParameter);
        RibbonGalleryScene.Write(gallery, ShouldExecuteCommand, false);
        gallery.SelectedItem = second[0];
        RibbonGalleryScene.Write(gallery, ShouldExecuteCommand, true);
        gallery.SelectedItem = null;

        await Assert.That(executed).IsEqualTo((1, first[1]));
        await Assert.That(command.Executions).IsEqualTo(1);
    }

    /// <summary>Verifies the gallery is disabled while its command cannot run, and enabled when it can.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GalleryFollowsWhetherItsCommandCanRun()
    {
        // The gallery has its template and its items, so that the enabled state runs down the whole tree of the gallery.
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var command = new CountingCommand();
        command.Allow(false);

        gallery.Command = command;
        var disabled = gallery.IsEnabled;
        command.Allow(true);
        var enabled = gallery.IsEnabled;
        gallery.Command = null;
        command.Allow(false);

        await Assert.That(disabled).IsFalse();
        await Assert.That(enabled).IsTrue();
        await Assert.That(gallery.IsEnabled).IsTrue();
    }

    /// <summary>Verifies a command is previewed with the highlighted item once it is highlighted, and the preview is canceled when the highlight goes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightPreviewsTheCommand()
    {
        var (gallery, first, _) = CreateGallery();
        var command = new CountingCommand();
        gallery.Command = command;

        RibbonGalleryScene.Write(first[1], IsHighlighted, true);
        KeyTipScene.Pump();
        var previewed = (command.Previews, command.LastPreviewParameter);
        RibbonGalleryScene.Write(first[1], IsHighlighted, false);

        await Assert.That(previewed).IsEqualTo((1, first[1]));
        await Assert.That(command.Cancels).IsEqualTo(1);
    }

    /// <summary>Verifies the gallery follows the current item of the view of its items when it is asked to.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectedItemFollowsTheCurrentItem()
    {
        var gallery = new RibbonGallery { IsSynchronizedWithCurrentItem = true };
        var categories = new ObservableCollection<RibbonGalleryCategory>();
        for (var index = 0; index < ItemCount; index++)
        {
            categories.Add(RibbonGalleryScene.CreateCategory(index, ItemCount));
        }

        gallery.ItemsSource = categories;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var view = CollectionViewSource.GetDefaultView(categories);

        _ = view.MoveCurrentToPosition(1);
        var followed = gallery.SelectedItem;
        var category = categories[1];

        await Assert.That(followed).IsSameReferenceAs(category.Items[0]);
    }

    /// <summary>Verifies selecting an item moves the current item of the view of the items to its category.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CurrentItemFollowsTheSelectedItem()
    {
        var gallery = new RibbonGallery { IsSynchronizedWithCurrentItem = true };
        var categories = new ObservableCollection<RibbonGalleryCategory>();
        for (var index = 0; index < ItemCount; index++)
        {
            categories.Add(RibbonGalleryScene.CreateCategory(index, ItemCount));
        }

        gallery.ItemsSource = categories;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var view = CollectionViewSource.GetDefaultView(categories);

        gallery.SelectedItem = categories[ItemCount - 1].Items[1];

        await Assert.That(view.CurrentItem).IsSameReferenceAs(categories[ItemCount - 1]);
    }

    /// <summary>Verifies a gallery of data: the category style gives the categories their items and headers, the gallery item style the items their size, and data items are selected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataItemsAreSelectedThroughTheirContainers()
    {
        var gallery = new RibbonGallery();
        var categoryStyle = new Style(typeof(RibbonGalleryCategory));
        categoryStyle.Setters.Add(new Setter(ItemsControl.ItemsSourceProperty, new Binding(nameof(CategoryData.Items))));
        categoryStyle.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding(nameof(CategoryData.Name))));
        var itemStyle = new Style(typeof(RibbonGalleryItem));
        itemStyle.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, RibbonGalleryScene.ItemWidth));
        gallery.CategoryStyle = categoryStyle;
        gallery.GalleryItemStyle = itemStyle;
        gallery.ItemsSource = new[] { new CategoryData(Recent, ["a", "b"]), new CategoryData("Old", ["c", "d"]) };
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var category = RibbonGalleryScene.CategoryAt(gallery, 0);
        var container = RibbonGalleryScene.ItemAt(category, 1);

        gallery.SelectedItem = "b";
        var selected = (container.IsSelected, gallery.SelectedItem, category.ItemContainerGenerator.ItemFromContainer(container));
        container.IsSelected = false;
        RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 1), 0).IsSelected = true;

        await Assert.That(category.Header).IsEqualTo(Recent);
        await Assert.That(category.Items.Count).IsEqualTo(Pair);
        await Assert.That(container.MinWidth).IsEqualTo(RibbonGalleryScene.ItemWidth);
        await Assert.That(selected).IsEqualTo((true, "b", "b"));
        await Assert.That(gallery.SelectedItem).IsEqualTo("c");
    }

    /// <summary>Counts the selected containers of a gallery.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <returns>The number of containers.</returns>
    private static int SelectedCount(RibbonGallery gallery) => RibbonGalleryScene.Read<System.Collections.ICollection>(gallery, "SelectedContainers").Count;

    /// <summary>Creates a gallery of two categories of items that are the containers themselves, and lays it out.</summary>
    /// <returns>The gallery and the items of its categories.</returns>
    private static (RibbonGallery Gallery, RibbonGalleryItem[] First, RibbonGalleryItem[] Second) CreateGallery()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        return (gallery, ItemsOf((RibbonGalleryCategory)gallery.Items[0]), ItemsOf((RibbonGalleryCategory)gallery.Items[1]));
    }

    /// <summary>Gets the gallery items of a category.</summary>
    /// <param name="category">The category.</param>
    /// <returns>The items.</returns>
    private static RibbonGalleryItem[] ItemsOf(RibbonGalleryCategory category)
    {
        var items = new RibbonGalleryItem[category.Items.Count];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = (RibbonGalleryItem)category.Items[index];
        }

        return items;
    }

    /// <summary>A command that counts how it is used.</summary>
    private sealed class CountingCommand : IPreviewCommand
    {
        /// <summary>Whether the command can run.</summary>
        private bool _allowed = true;

        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged;

        /// <summary>Gets the number of times the command ran.</summary>
        public int Executions { get; private set; }

        /// <summary>Gets the parameter the command ran with last.</summary>
        public object? LastParameter { get; private set; }

        /// <summary>Gets the number of times the command was previewed.</summary>
        public int Previews { get; private set; }

        /// <summary>Gets the parameter the command was previewed with last.</summary>
        public object? LastPreviewParameter { get; private set; }

        /// <summary>Gets the number of times a preview was canceled.</summary>
        public int Cancels { get; private set; }

        /// <summary>Tells whether the command can run, and tells the listeners that this changed.</summary>
        /// <param name="value">Whether the command can run.</param>
        public void Allow(bool value)
        {
            _allowed = value;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => _allowed;

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            Executions++;
            LastParameter = parameter;
        }

        /// <inheritdoc/>
        public void Preview(object? parameter)
        {
            Previews++;
            LastPreviewParameter = parameter;
        }

        /// <inheritdoc/>
        public void CancelPreview() => Cancels++;
    }

    /// <summary>A category of the data of a gallery.</summary>
    /// <param name="Name">The name, which is the header of the category.</param>
    /// <param name="Items">The items.</param>
    private sealed record CategoryData(string Name, string[] Items);
}

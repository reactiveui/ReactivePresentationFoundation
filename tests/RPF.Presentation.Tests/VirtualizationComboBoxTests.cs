// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the drop-down of a combo box whose items panel is a virtualizing stack panel realizes only the containers in view.</summary>
[NotInParallel]
public sealed class VirtualizationComboBoxTests
{
    /// <summary>The number of items of the combo box.</summary>
    private const int ItemCount = 10_000;

    /// <summary>The height of the drop-down.</summary>
    private const double DropDownHeight = 200;

    /// <summary>The most containers realized for a short drop-down with the default cache.</summary>
    private const int RealizedLimit = 100;

    /// <summary>The selected item of the scenarios that start with a selection.</summary>
    private const int Selected = 5_000;

    /// <summary>The item selected while the drop-down is open.</summary>
    private const int Reselected = 9_000;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies the open drop-down hosts a bounded number of containers for a large list, in a virtualizing stack panel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropDownRealizesOnlyTheContainersInView()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var combo = CreateCombo();
            var owner = new Window { Content = combo };
            owner.Show();
            combo.IsDropDownOpen = true;
            var realized = Count(combo);
            var host = (combo.ItemContainerGenerator.ContainerFromIndex(0) as UIElement)?.VisualParent as Panel;
            var farAway = combo.ItemContainerGenerator.ContainerFromIndex(Reselected);
            combo.IsDropDownOpen = false;

            // Asking a closed combo box for a container makes it generate its own containers, so the released host is checked instead.
            var afterClose = host?.Children.Count ?? -1;
            owner.Close();
            return (realized, host is VirtualizingStackPanel, farAway is null, afterClose);
        });

        await Assert.That(result.realized).IsGreaterThan(0);
        await Assert.That(result.realized).IsLessThan(RealizedLimit);
        await Assert.That(result.Item2).IsTrue();
        await Assert.That(result.Item3).IsTrue();
        await Assert.That(result.afterClose).IsEqualTo(0);
    }

    /// <summary>Verifies the selected item is scrolled into view and shown selected when the drop-down opens.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropDownRevealsTheSelectedItem()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var combo = CreateCombo();
            combo.SelectedIndex = Selected;
            var owner = new Window { Content = combo };
            owner.Show();
            combo.IsDropDownOpen = true;
            var container = combo.ItemContainerGenerator.ContainerFromIndex(Selected) as ComboBoxItem;
            var state = (container is not null, container?.IsSelected == true, Count(combo));
            combo.IsDropDownOpen = false;
            owner.Close();
            return state;
        });

        await Assert.That(result.Item1).IsTrue();
        await Assert.That(result.Item2).IsTrue();
        await Assert.That(result.Item3).IsLessThan(RealizedLimit);
    }

    /// <summary>Verifies selecting an item while the drop-down is open scrolls it into view and marks its container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectingWhileOpenRealizesTheContainer()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var combo = CreateCombo();
            var owner = new Window { Content = combo };
            owner.Show();
            combo.IsDropDownOpen = true;
            combo.SelectedIndex = Reselected;
            var container = combo.ItemContainerGenerator.ContainerFromIndex(Reselected) as ComboBoxItem;
            var state = (container is not null, container?.IsSelected == true, Count(combo));
            combo.IsDropDownOpen = false;
            owner.Close();
            return state;
        });

        await Assert.That(result.Item1).IsTrue();
        await Assert.That(result.Item2).IsTrue();
        await Assert.That(result.Item3).IsLessThan(RealizedLimit);
    }

    /// <summary>Creates a combo box with many items whose drop-down hosts them in a virtualizing stack panel.</summary>
    /// <returns>The combo box.</returns>
    private static ComboBox CreateCombo()
    {
        var items = new List<int>(ItemCount);
        for (var index = 0; index < ItemCount; index++)
        {
            items.Add(index);
        }

        FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
        return new() { ItemsSource = items, MaxDropDownHeight = DropDownHeight, ItemsPanel = new(new(typeof(VirtualizingStackPanel))) };
    }

    /// <summary>Counts the items of a combo box that have a container.</summary>
    /// <param name="combo">The combo box.</param>
    /// <returns>The number of realized containers.</returns>
    private static int Count(ComboBox combo)
    {
        var count = 0;
        for (var index = 0; index < ItemCount; index++)
        {
            count += combo.ItemContainerGenerator.ContainerFromIndex(index) is null ? 0 : 1;
        }

        return count;
    }
}

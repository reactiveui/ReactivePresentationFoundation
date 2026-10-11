// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies explicit container selection, source occurrences, and ownership.</summary>
[NotInParallel]
public sealed class ComboBoxItemTests
{
    /// <summary>Stores the repeated middle item label.</summary>
    private const string MiddleText = "middle";

    /// <summary>Stores the second item index.</summary>
    private const int SecondIndex = 1;

    /// <summary>Stores the third item index.</summary>
    private const int ThirdIndex = 2;

    /// <summary>Stores the fourth item index.</summary>
    private const int FourthIndex = 3;

    /// <summary>Stores the test control width.</summary>
    private const double ControlWidth = 200;

    /// <summary>Stores the test control height.</summary>
    private const double ControlHeight = 40;

    /// <summary>Stores the text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement for visual selection layout.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Preselected items synchronize the owner before layout and publish coherent peer flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitSelectionSynchronizesOwnerAndPeerEvents()
    {
        var first = new ComboBoxItem { Content = "first", IsSelected = true };
        var second = new ComboBoxItem { Content = "second" };
        var combo = new ComboBox();
        _ = combo.Items.Add(first);
        _ = combo.Items.Add(second);
        var initialIndex = combo.SelectedIndex;
        var coherent = true;
        var selectedEvents = 0;
        var unselectedEvents = 0;
        first.Unselected += (_, _) =>
        {
            unselectedEvents++;
            coherent &= combo.SelectedIndex == 1 && !first.IsSelected && second.IsSelected;
        };
        second.Selected += (_, _) =>
        {
            selectedEvents++;
            coherent &= combo.SelectedIndex == 1 && !first.IsSelected && second.IsSelected;
        };
        second.IsSelected = true;
        var selected = combo.SelectedItem;
        var face = combo.SelectionBoxItem;
        await Assert.That(initialIndex).IsEqualTo(0);
        await Assert.That(selected).IsSameReferenceAs(second);
        await Assert.That(face).IsEqualTo("second");
        await Assert.That(selectedEvents).IsEqualTo(1);
        await Assert.That(unselectedEvents).IsEqualTo(1);
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Positional deltas preserve a selected duplicate occurrence rather than jumping to its first reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateSelectionSurvivesInsertMoveAndUnrelatedRemoval()
    {
        var duplicate = new object();
        var source = new ObservableCollection<object> { duplicate, MiddleText, duplicate };
        var combo = new ComboBox { ItemsSource = source };
        combo.SelectedIndex = ThirdIndex;
        source.Insert(0, "prefix");
        var afterInsert = combo.SelectedIndex;
        source.Move(FourthIndex, SecondIndex);
        var afterMove = combo.SelectedIndex;
        source.RemoveAt(ThirdIndex);
        var afterRemove = combo.SelectedIndex;
        source[0] = "replacement";
        var afterReplace = combo.SelectedIndex;
        source.RemoveAt(SecondIndex);
        await Assert.That(afterInsert).IsEqualTo(FourthIndex);
        await Assert.That(afterMove).IsEqualTo(SecondIndex);
        await Assert.That(afterRemove).IsEqualTo(SecondIndex);
        await Assert.That(afterReplace).IsEqualTo(SecondIndex);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
        await Assert.That(combo.SelectedItem).IsNull();
    }

    /// <summary>Reset notifications match the selected duplicate's ordinal and clear a replaced occurrence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceResetPreservesDuplicateOrdinalAndReplacementClearsSelection()
    {
        var duplicate = new object();
        var combo = new ComboBox { ItemsSource = new object[] { duplicate, MiddleText, duplicate } };
        combo.SelectedIndex = ThirdIndex;
        combo.ItemsSource = new object[] { "prefix", duplicate, MiddleText, duplicate };
        var afterReset = combo.SelectedIndex;
        combo.ItemsSource = null;
        _ = combo.Items.Add(duplicate);
        _ = combo.Items.Add(duplicate);
        combo.SelectedIndex = SecondIndex;
        combo.Items[SecondIndex] = duplicate;
        var afterSameReferenceReplacement = combo.SelectedIndex;
        combo.Items[SecondIndex] = new();
        await Assert.That(afterReset).IsEqualTo(FourthIndex);
        await Assert.That(afterSameReferenceReplacement).IsEqualTo(SecondIndex);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Physical navigation and text search exclude disabled and hidden explicit containers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationAndTextSearchSkipIneligibleContainers()
    {
        var disabled = new ComboBoxItem { Content = "Alpha disabled", IsEnabled = false };
        var hidden = new ComboBoxItem { Content = "Alpha hidden", Visibility = Visibility.Collapsed };
        var eligible = new ComboBoxItem { Content = "Alpha eligible" };
        var combo = new ComboBox();
        _ = combo.Items.Add(disabled);
        _ = combo.Items.Add(hidden);
        _ = combo.Items.Add(eligible);
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Home) { RoutedEvent = UIElement.KeyDownEvent });
        var afterHome = combo.SelectedIndex;
        combo.SelectedIndex = -1;
        combo.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("alpha") { RoutedEvent = UIElement.TextInputEvent });
        await Assert.That(afterHome).IsEqualTo(ThirdIndex);
        await Assert.That(combo.SelectedIndex).IsEqualTo(ThirdIndex);
        await Assert.That(eligible.IsSelected).IsTrue();
        await Assert.That(disabled.IsSelected).IsFalse();
        await Assert.That(hidden.IsSelected).IsFalse();
    }

    /// <summary>Removing an explicit container releases ownership so another combo can adopt its selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedContainerCanBeReusedWithoutChangingPreviousOwner()
    {
        var item = new ComboBoxItem { Content = "reusable", IsSelected = true };
        var first = new ComboBox();
        _ = first.Items.Add(item);
        first.Items.RemoveAt(0);
        item.IsSelected = true;
        var second = new ComboBox();
        _ = second.Items.Add(item);
        await Assert.That(first.SelectedIndex).IsEqualTo(-1);
        await Assert.That(second.SelectedItem).IsSameReferenceAs(item);
        await Assert.That(second.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Container preparation rejects ownership claimed by another selector without stealing it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignOwnershipIsRejectedAndOriginalOwnerRemainsConnected()
    {
        var item = new ComboBoxItem { Content = "owned", IsSelected = true };
        var original = new ComboBox();
        _ = original.Items.Add(item);
        var foreign = new ContainerProbe();
        await Assert.That(() => foreign.Items.Add(item)).Throws<InvalidOperationException>();
        foreign.Prepare(item);
        await Assert.That(item.Parent).IsSameReferenceAs(original);
        item.IsSelected = false;
        await Assert.That(original.SelectedIndex).IsEqualTo(-1);
        await Assert.That(foreign.SelectedIndex).IsEqualTo(-1);
        await Assert.That(foreign.CreateContainer()).IsTypeOf<ComboBoxItem>();
    }

    /// <summary>Collection observers and selection observers see committed explicit-container flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingSelectedContainerPublishesCommittedOwnerState()
    {
        var item = new ComboBoxItem { Content = "removed", IsSelected = true };
        var combo = new ComboBox();
        _ = combo.Items.Add(item);
        var coherent = true;
        item.Unselected += (_, _) => coherent &= combo.SelectedIndex == -1 && combo.SelectedItem is null;
        combo.SelectionChanged += (_, _) => coherent &= !item.IsSelected && combo.SelectedIndex == -1;
        ((System.Collections.Specialized.INotifyCollectionChanged)combo.Items).CollectionChanged += (_, _) => coherent &= !item.IsSelected && combo.SelectedIndex == -1;
        combo.Items.RemoveAt(0);
        await Assert.That(coherent).IsTrue();
        await Assert.That(item.IsSelected).IsFalse();
        await Assert.That(combo.SelectedItem).IsNull();
    }

    /// <summary>A selected visual keeps its item parent while the selection box shows a separate projection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedVisualKeepsExplicitContentOwnership()
    {
        var leaf = new TextBlock { Text = "visual selection" };
        var item = new ComboBoxItem { Content = leaf, IsSelected = true };
        var combo = new ComboBox();
        _ = combo.Items.Add(item);
        _ = new StackPanel().Children.Add(combo);
        combo.Measure(new(ControlWidth, ControlHeight));
        combo.Arrange(new(0, 0, ControlWidth, ControlHeight));
        await Assert.That(leaf.Parent).IsSameReferenceAs(item);
        await Assert.That(combo.SelectedItem).IsSameReferenceAs(item);
        await Assert.That(combo.SelectionBoxItem).IsNotSameReferenceAs(leaf);
        await Assert.That(combo.SelectionBoxItem?.GetType().Name).IsEqualTo("ComboBoxSelectionVisual");
        await Assert.That(Aero2ButtonThemeTests.Part<ContentPresenter>(combo, "contentPresenter").Content).IsSameReferenceAs(combo.SelectionBoxItem);
        await Assert.That(combo.Text).IsEqualTo("visual selection");
        await Assert.That(leaf.DesiredSize.Width).IsGreaterThan(0);
    }

    /// <summary>Exposes canonical protected container hooks for ownership-contract tests.</summary>
    private sealed class ContainerProbe : ComboBox
    {
        /// <summary>Creates the default data-item container.</summary>
        /// <returns>The generated container.</returns>
        public DependencyObject CreateContainer() => GetContainerForItemOverride();

        /// <summary>Attempts to prepare an explicit item container.</summary>
        /// <param name="item">The explicit item.</param>
        public void Prepare(ComboBoxItem item) => PrepareContainerForItemOverride(item, item);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies dropdown navigation and editable text presentation.</summary>
public sealed class ComboBoxTests
{
    /// <summary>Navigation selects endpoints and dropdown activation keys update state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardNavigationAndActivationUpdateSelectionAndOpenState()
    {
        var combo = new ComboBox();
        _ = combo.Items.Add("first");
        _ = combo.Items.Add("second");
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Down) { RoutedEvent = UIElement.KeyDownEvent });
        var afterDown = combo.SelectedIndex;
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.End) { RoutedEvent = UIElement.KeyDownEvent });
        var afterEnd = combo.SelectedIndex;
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Home) { RoutedEvent = UIElement.KeyDownEvent });
        var afterHome = combo.SelectedIndex;
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Down, System.Windows.Input.ModifierKeys.Alt) { RoutedEvent = UIElement.KeyDownEvent });
        var afterOpen = combo.IsDropDownOpen;
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Escape) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(afterDown).IsEqualTo(0);
        await Assert.That(afterEnd).IsEqualTo(1);
        await Assert.That(afterHome).IsEqualTo(0);
        await Assert.That(afterOpen).IsTrue();
        await Assert.That(combo.IsDropDownOpen).IsFalse();
    }

    /// <summary>Committed text selects the matching item and updates the selection face.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextSearchFindsCaseInsensitivePrefix()
    {
        var combo = new ComboBox();
        _ = combo.Items.Add("Alpha");
        _ = combo.Items.Add("Beta");
        combo.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("be") { RoutedEvent = UIElement.TextInputEvent });
        await Assert.That(combo.SelectedIndex).IsEqualTo(1);
        await Assert.That(combo.SelectionBoxItem).IsEqualTo("Beta");
        await Assert.That(combo.Text).IsEqualTo("Beta");
    }

    /// <summary>Disabled controls ignore physical navigation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledNavigationDoesNotChangeSelection()
    {
        var combo = new ComboBox { IsEnabled = false };
        _ = combo.Items.Add("first");
        combo.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Down) { RoutedEvent = UIElement.KeyDownEvent });
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Search uses an explicit member path while presentation uses the display path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextSearchPathSelectsItemAndDisplayMemberFormatsFace()
    {
        var combo = new ComboBox { DisplayMemberPath = nameof(TextBlock.Text) };
        var first = new TextBlock { Text = "First", Name = "alpha" };
        var second = new TextBlock { Text = "Second", Name = "bravo" };
        _ = combo.Items.Add(first);
        _ = combo.Items.Add(second);
        TextSearch.SetTextPath(combo, nameof(FrameworkElement.Name));
        combo.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("br") { RoutedEvent = UIElement.TextInputEvent });
        var selected = combo.SelectedItem;
        var face = combo.SelectionBoxItem;
        var text = combo.Text;
        await Assert.That(selected).IsSameReferenceAs(second);
        await Assert.That(face).IsEqualTo("Second");
        await Assert.That(text).IsEqualTo("bravo");
    }

    /// <summary>The composed selection face and editor honor the owner content alignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentAlignmentFlowsToSelectionFaceAndEditor()
    {
        var combo = new ComboBox
        {
            HorizontalContentAlignment = HorizontalAlignment.Right,
            VerticalContentAlignment = VerticalAlignment.Bottom,
        };
        _ = combo.Items.Add("aligned");
        combo.SelectedIndex = 0;

        var face = FindVisualChild<Button>(combo)!;
        var editor = FindVisualChild<TextBox>(combo)!;
        await Assert.That(face.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(face.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Bottom);
        await Assert.That(editor.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(editor.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Bottom);
    }

    /// <summary>Finds the first visual descendant of the requested type.</summary>
    /// <typeparam name="T">The requested visual type.</typeparam>
    /// <param name="root">The visual subtree root.</param>
    /// <returns>The first matching descendant, or null.</returns>
    private static T? FindVisualChild<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                return match;
            }

            if (FindVisualChild<T>(child) is { } descendant)
            {
                return descendant;
            }
        }

        return null;
    }
}

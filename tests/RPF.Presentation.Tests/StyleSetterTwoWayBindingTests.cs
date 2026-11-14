// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a two-way binding as the value of a style setter writes a value the element gives itself back to its source, as in WPF.</summary>
public sealed class StyleSetterTwoWayBindingTests
{
    /// <summary>The index of the last of the items of the list box.</summary>
    private const int Last = 2;

    /// <summary>A width of a source element.</summary>
    private const double SourceWidth = 50;

    /// <summary>A width typed into a text box.</summary>
    private const double TypedWidth = 42.5;

    /// <summary>A name typed into a text box.</summary>
    private const string Typed = "typed";

    /// <summary>Verifies a value a control gives itself on top of the style reaches the source, and the source keeps driving the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentValueIsWrittenToTheSource()
    {
        var source = new SelectableItem();
        var item = new ListBoxItem { DataContext = source, Style = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.TwoWay }) };
        source.IsSelected = true;
        var fromSource = item.IsSelected;

        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        var written = source.IsSelected;
        source.IsSelected = true;
        var again = item.IsSelected;
        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        var writtenAgain = source.IsSelected;

        await Assert.That((fromSource, written, again, writtenAgain)).IsEqualTo((true, false, true, false));
    }

    /// <summary>Verifies a one-way binding, and one that is updated explicitly, leave the source alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneWayAndExplicitBindingsLeaveTheSourceAlone()
    {
        var oneWaySource = new SelectableItem { IsSelected = true };
        var oneWay = new ListBoxItem { DataContext = oneWaySource, Style = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.OneWay }) };
        var explicitSource = new SelectableItem { IsSelected = true };
        var explicitBinding = new Binding(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        var updatedExplicitly = new ListBoxItem { DataContext = explicitSource, Style = CreateStyle(explicitBinding) };

        oneWay.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        updatedExplicitly.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        var result = (OneWay: oneWay.IsSelected, OneWaySource: oneWaySource.IsSelected, Explicit: updatedExplicitly.IsSelected, ExplicitSource: explicitSource.IsSelected);

        await Assert.That(result).IsEqualTo((false, true, false, true));
    }

    /// <summary>
    /// Verifies a value an element gives itself on top of a style lasts while the style is evaluated again to the value it already gave,
    /// which happens when another styled element is created.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentValueSurvivesAStyleRefresh()
    {
        var bound = new ListBoxItem { DataContext = new SelectableItem { IsSelected = true }, Style = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.OneWay }) };
        var plainStyle = new Style(typeof(ListBoxItem));
        plainStyle.Setters.Add(new Setter(ListBoxItem.IsSelectedProperty, true));
        var plain = new ListBoxItem { Style = plainStyle };
        _ = new ListBoxItem { DataContext = new SelectableItem(), Style = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.OneWay }) };

        bound.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        plain.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        _ = new ListBoxItem { DataContext = new SelectableItem(), Style = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.OneWay }) };
        var kept = (bound.IsSelected, plain.IsSelected);
        plainStyle = new(typeof(ListBoxItem));
        plain.Style = plainStyle;
        var afterStyleChange = plain.IsSelected;

        await Assert.That(kept).IsEqualTo((false, false));
        await Assert.That(afterStyleChange).IsFalse();
    }

    /// <summary>Verifies a local value takes the place of the binding and is not written to the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalValueIsNotWrittenToTheSource()
    {
        var source = new SelectableItem { IsSelected = true };
        var item = new ListBoxItem { DataContext = source, Style = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.TwoWay }) };

        item.IsSelected = false;
        var result = (item.IsSelected, source.IsSelected);

        await Assert.That(result).IsEqualTo((false, true));
    }

    /// <summary>Verifies the value goes back through the converter of the binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueIsConvertedBack()
    {
        var source = new SelectableItem { IsSelected = true };
        var binding = new Binding(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.TwoWay, Converter = new Negation() };
        var item = new ListBoxItem { DataContext = source, Style = CreateStyle(binding) };
        var negated = item.IsSelected;

        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, true);
        var written = source.IsSelected;

        await Assert.That((negated, written)).IsEqualTo((false, false));
    }

    /// <summary>Verifies the selection of a list box reaches the items behind its containers through the item container style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectionOfAListBoxReachesItsItems()
    {
        SelectableItem[] items = [new(), new(), new()];
        var list = new ListBox
        {
            ItemsSource = items,
            ItemContainerStyle = CreateStyle(new(nameof(SelectableItem.IsSelected)) { Mode = BindingMode.TwoWay }),
        };
        _ = list.ItemContainerGenerator.ContainerFromIndex(0);
        list.SelectedIndex = 1;
        var first = (items[0].IsSelected, items[1].IsSelected, items[Last].IsSelected);
        list.SelectedIndex = Last;
        var second = (items[0].IsSelected, items[1].IsSelected, items[Last].IsSelected);
        items[0].IsSelected = true;
        var fromItem = list.SelectedIndex;

        await Assert.That(first).IsEqualTo((false, true, false));
        await Assert.That(second).IsEqualTo((false, false, true));
        await Assert.That(fromItem).IsEqualTo(0);
    }

    /// <summary>Verifies a property that is updated when the focus is lost is written at once while the element does not have the focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextIsWrittenWithoutTheFocus()
    {
        var source = new SelectableItem();
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(TextBox.TextProperty, new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.TwoWay }));
        var box = new TextBox { DataContext = source, Style = style };

        box.SetCurrentValue(TextBox.TextProperty, Typed);

        await Assert.That(source.Name).IsEqualTo(Typed);
    }

    /// <summary>Verifies a property that is updated when the focus is lost is written when the element loses the keyboard focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task TextIsWrittenWhenTheFocusIsLost()
    {
        var source = new SelectableItem();
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(TextBox.TextProperty, new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.TwoWay }));
        var box = new TextBox { DataContext = source, Style = style };
        _ = Keyboard.Focus(box);
        var focused = box.IsKeyboardFocusWithin;

        box.SetCurrentValue(TextBox.TextProperty, Typed);
        var whileFocused = source.Name;
        _ = Keyboard.Focus(null);
        var afterFocus = source.Name;

        await Assert.That(focused).IsTrue();
        await Assert.That(whileFocused).IsEqualTo(string.Empty);
        await Assert.That(afterFocus).IsEqualTo(Typed);
    }

    /// <summary>Verifies a value of another type is converted both ways as a binding converts by default: a number is shown as text, and typed text becomes a number.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValuesAreConvertedByDefault()
    {
        var source = new FrameworkElement { Width = SourceWidth };
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(TextBox.TextProperty, new Binding { Path = new(FrameworkElement.WidthProperty), Mode = BindingMode.TwoWay, ConverterCulture = CultureInfo.InvariantCulture }));
        var box = new TextBox { DataContext = source, Style = style };
        var shown = box.Text;

        box.SetCurrentValue(TextBox.TextProperty, TypedWidth.ToString(CultureInfo.InvariantCulture));
        var written = source.Width;
        box.SetCurrentValue(TextBox.TextProperty, Typed);
        var afterText = source.Width;

        await Assert.That(shown).IsEqualTo(SourceWidth.ToString(CultureInfo.InvariantCulture));
        await Assert.That(written).IsEqualTo(TypedWidth);
        await Assert.That(afterText).IsEqualTo(TypedWidth);
    }

    /// <summary>Creates a style for a list box item that binds whether it is selected.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(Binding binding)
    {
        var style = new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(ListBoxItem.IsSelectedProperty, binding));
        return style;
    }

    /// <summary>A converter that negates a truth value both ways.</summary>
    private sealed class Negation : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is false;

        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Convert(value, targetType, parameter, culture);
    }
}

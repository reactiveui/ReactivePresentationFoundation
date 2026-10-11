// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a two-way MultiBinding or PriorityBinding as the value of a style setter writes back as a local binding does.</summary>
public sealed class StyleSetterAggregateWriteBackTests
{
    /// <summary>The full name typed into a text box.</summary>
    private const string Typed = "Ada Lovelace";

    /// <summary>A first name.</summary>
    private const string Alan = "Alan";

    /// <summary>A last name.</summary>
    private const string Turing = "Turing";

    /// <summary>The full name of the first and the last name.</summary>
    private const string AlanTuring = "Alan Turing";

    /// <summary>The first part of the typed name.</summary>
    private const string Ada = "Ada";

    /// <summary>The last part of the typed name.</summary>
    private const string Lovelace = "Lovelace";

    /// <summary>The name of the source that supplies the value last.</summary>
    private const string Fallback = "fallback";

    /// <summary>Verifies the converter of the MultiBinding splits the value and each part reaches the source of its child binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiBindingWritesEachChild()
    {
        var source = new NamePair { First = Alan, Last = Turing };
        var box = new TextBox { DataContext = source, Style = CreateMultiStyle(new(), BindingMode.TwoWay) };
        var shown = box.Text;

        box.SetCurrentValue(TextBox.TextProperty, Typed);
        var written = (source.First, source.Last);
        source.Last = "King";
        var followed = box.Text;

        await Assert.That(shown).IsEqualTo(AlanTuring);
        await Assert.That(written).IsEqualTo((Ada, Lovelace));
        await Assert.That(followed).IsEqualTo("Ada King");
    }

    /// <summary>Verifies a MultiBinding that is one-way, and a local value, do not write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneWayMultiBindingAndLocalValueDoNotWrite()
    {
        var oneWaySource = new NamePair { First = Alan, Last = Turing };
        var oneWay = new TextBox { DataContext = oneWaySource, Style = CreateMultiStyle(new(), BindingMode.OneWay) };
        var twoWaySource = new NamePair { First = Alan, Last = Turing };
        var twoWay = new TextBox { DataContext = twoWaySource, Style = CreateMultiStyle(new(), BindingMode.TwoWay) };

        oneWay.SetCurrentValue(TextBox.TextProperty, Typed);
        twoWay.Text = Typed;

        await Assert.That((oneWaySource.First, oneWaySource.Last, twoWaySource.First, twoWaySource.Last)).IsEqualTo((Alan, Turing, Alan, Turing));
    }

    /// <summary>Verifies a DoNothing entry of the converter leaves its source alone and the others are written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoNothingEntryLeavesItsSourceAlone()
    {
        var source = new NamePair { First = Alan, Last = Turing };
        var box = new TextBox { DataContext = source, Style = CreateMultiStyle(new() { Last = Binding.DoNothing }, BindingMode.TwoWay) };

        box.SetCurrentValue(TextBox.TextProperty, Typed);

        await Assert.That((source.First, source.Last)).IsEqualTo((Ada, Turing));
    }

    /// <summary>Verifies an UnsetValue entry of the converter, or a converter that gives nothing back, writes no source, as for a local binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsetValueEntryWritesNothing()
    {
        var source = new NamePair { First = Alan, Last = Turing };
        var box = new TextBox { DataContext = source, Style = CreateMultiStyle(new() { Last = DependencyProperty.UnsetValue }, BindingMode.TwoWay) };
        var noConverterSource = new NamePair { First = Alan, Last = Turing };
        var multi = new MultiBinding { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, StringFormat = "{0} {1}" };
        multi.Bindings.Add(new Binding(nameof(NamePair.First)));
        multi.Bindings.Add(new Binding(nameof(NamePair.Last)));
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(TextBox.TextProperty, multi));
        var withoutConverter = new TextBox { DataContext = noConverterSource, Style = style };

        box.SetCurrentValue(TextBox.TextProperty, Typed);
        withoutConverter.SetCurrentValue(TextBox.TextProperty, Typed);

        await Assert.That((source.First, source.Last, noConverterSource.First, noConverterSource.Last)).IsEqualTo((Alan, Turing, Alan, Turing));
    }

    /// <summary>Verifies the MultiBinding of a setter of a style trigger writes back while the trigger is active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiBindingOfATriggerSetterWritesBack()
    {
        var source = new NamePair { First = Alan, Last = Turing };
        var style = new Style(typeof(TextBox));
        var trigger = new Trigger { Property = FrameworkElement.TagProperty, Value = "on" };
        trigger.Setters.Add(new Setter(TextBox.TextProperty, CreateMulti(new(), BindingMode.TwoWay)));
        style.Triggers.Add(trigger);
        var box = new TextBox { DataContext = source, Style = style };

        box.Tag = "on";
        var shown = box.Text;
        box.SetCurrentValue(TextBox.TextProperty, Typed);

        await Assert.That(shown).IsEqualTo(AlanTuring);
        await Assert.That((source.First, source.Last)).IsEqualTo((Ada, Lovelace));
    }

    /// <summary>Verifies a PriorityBinding writes to the binding that supplies the value, which changes with the data context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PriorityBindingWritesToTheBindingThatSuppliesTheValue()
    {
        var fallbackSource = new SelectableItem { Name = Fallback };
        var preferredSource = new NamePair { First = "preferred" };
        var box = new TextBox { DataContext = fallbackSource, Style = CreatePriorityStyle(BindingMode.TwoWay) };
        var fromFallback = box.Text;

        box.SetCurrentValue(TextBox.TextProperty, "one");
        var fallbackWritten = fallbackSource.Name;
        box.DataContext = preferredSource;
        var fromPreferred = box.Text;
        box.SetCurrentValue(TextBox.TextProperty, "two");

        await Assert.That((fromFallback, fallbackWritten)).IsEqualTo((Fallback, "one"));
        await Assert.That((fromPreferred, preferredSource.First)).IsEqualTo(("preferred", "two"));
        await Assert.That(fallbackSource.Name).IsEqualTo("one");
    }

    /// <summary>Verifies a PriorityBinding whose child is one-way does not write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneWayPriorityBindingDoesNotWrite()
    {
        var source = new SelectableItem { Name = Fallback };
        var box = new TextBox { DataContext = source, Style = CreatePriorityStyle(BindingMode.OneWay) };

        box.SetCurrentValue(TextBox.TextProperty, "typed");

        await Assert.That(source.Name).IsEqualTo(Fallback);
    }

    /// <summary>Creates a MultiBinding that joins and splits the names.</summary>
    /// <param name="converter">The converter.</param>
    /// <param name="mode">The direction of the binding.</param>
    /// <returns>The binding.</returns>
    private static MultiBinding CreateMulti(NameConverter converter, BindingMode mode)
    {
        var multi = new MultiBinding { Mode = mode, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, Converter = converter };
        multi.Bindings.Add(new Binding(nameof(NamePair.First)));
        multi.Bindings.Add(new Binding(nameof(NamePair.Last)));
        return multi;
    }

    /// <summary>Creates a style for a text box whose text is a MultiBinding.</summary>
    /// <param name="converter">The converter.</param>
    /// <param name="mode">The direction of the binding.</param>
    /// <returns>The style.</returns>
    private static Style CreateMultiStyle(NameConverter converter, BindingMode mode)
    {
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(TextBox.TextProperty, CreateMulti(converter, mode)));
        return style;
    }

    /// <summary>Creates a style for a text box whose text is a PriorityBinding of a preferred and a fallback source.</summary>
    /// <param name="mode">The direction of the children.</param>
    /// <returns>The style.</returns>
    private static Style CreatePriorityStyle(BindingMode mode)
    {
        var priority = new PriorityBinding();
        priority.Bindings.Add(new Binding(nameof(NamePair.First)) { Mode = mode, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        priority.Bindings.Add(new Binding(nameof(SelectableItem.Name)) { Mode = mode, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(TextBox.TextProperty, priority));
        return style;
    }

    /// <summary>Joins two names with a space and splits a full name at the space.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <summary>Gets or sets what is given back for the last name instead of the part of the full name.</summary>
        internal object? Last { get; set; }

        /// <inheritdoc/>
        public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) => $"{values[0]} {values[1]}";

        /// <inheritdoc/>
        public object?[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
        {
            var parts = ((string?)value ?? string.Empty).Split(' ');
            return [parts[0], Last ?? (parts.Length > 1 ? parts[1] : string.Empty)];
        }
    }
}

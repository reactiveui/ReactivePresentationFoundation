// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises application callbacks inside real relative-source producers.</summary>
[NotInParallel]
public sealed class RelativeSourceAuthorityTests
{
    /// <summary>The former source value.</summary>
    private const double OriginalValue = 17;

    /// <summary>The nested winner's source value.</summary>
    private const double WinnerValue = 53;

    /// <summary>The container realization extent.</summary>
    private const double LayoutExtent = 200;

    /// <summary>Retains the selected ancestor and its captured getter value after reparenting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterReparentingRetainsSelectedAncestor()
    {
        var target = new Border();
        var oldOwner = new SourceBorder { Value = OriginalValue, Child = target };
        var newOwner = new SourceBorder { Value = WinnerValue };
        var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(SourceBorder.Value))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(SourceBorder), 1),
        });
        oldOwner.Reenter = () =>
        {
            oldOwner.Child = null;
            newOwner.Child = target;
        };
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        await Assert.That(((BindingExpression)expression).DataItem).IsSameReferenceAs(oldOwner);
        expression.Dispose();
    }

    /// <summary>Checks one failing previous-item converter does not strand an independent listener.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingPreviousListenerStillReconcilesLaterBinding()
    {
        var target = new Border();
        var original = new SourceItem { Value = OriginalValue };
        var replacement = new SourceItem { Value = WinnerValue };
        var source = new ObservableCollection<object> { original, new object() };
        var owner = new ItemsControl { ItemsSource = source, ItemTemplate = new() { Factory = item => item is SourceItem ? new Border() : target } };
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var converter = new ThrowingConverter();
        var width = target.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(SourceItem.Value)) { RelativeSource = RelativeSource.PreviousData, Converter = converter });
        var height = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(SourceItem.Value)) { RelativeSource = RelativeSource.PreviousData });
        converter.Failure = new InvalidOperationException("first relative observer");
        var failure = await Assert.That(() => source[0] = replacement).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(converter.Failure);
        await Assert.That(target.Height).IsEqualTo(WinnerValue);
        width.Dispose();
        height.Dispose();
    }

    /// <summary>Provides the CLR path of a generated item's data context.</summary>
    private sealed class SourceItem
    {
        /// <summary>Gets the value observed by the relative binding.</summary>
        public double Value { get; init; }
    }

    /// <summary>Provides an ordinary CLR getter with a single reentrant application callback.</summary>
    private sealed class SourceBorder : Border
    {
        /// <summary>Gets or sets the observed CLR value.</summary>
        public double Value
        {
            get
            {
                var captured = field;
                var callback = Reenter;
                Reenter = null;
                callback?.Invoke();
                return captured;
            }

            set;
        }

        /// <summary>Gets or sets the next getter callback.</summary>
        internal Action? Reenter { get; set; }
    }

    /// <summary>Introduces a real converter failure after initial binding attachment.</summary>
    private sealed class ThrowingConverter : IValueConverter
    {
        /// <summary>Gets or sets the original exception to propagate.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => Failure is { } failure ? throw failure : value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }
}

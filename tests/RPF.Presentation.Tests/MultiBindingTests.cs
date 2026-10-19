// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Exercises canonical ordered MultiBinding aggregation and expression lifetime.</summary>
public sealed class MultiBindingTests
{
    /// <summary>The number of child name bindings.</summary>
    private const int ChildBindingCount = 2;

    /// <summary>The surname-first converter parameter.</summary>
    private const string LastNameFirstParameter = "last-first";

    /// <summary>The original first-name value.</summary>
    private const string InitialFirstName = "Willa";

    /// <summary>The original last-name value.</summary>
    private const string InitialLastName = "Cather";

    /// <summary>The replacement first-name value.</summary>
    private const string ChangedFirstName = "Isak";

    /// <summary>The replacement last-name value.</summary>
    private const string ChangedLastName = "Dinesen";

    /// <summary>The aggregate fallback value.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The ordinary first-name and last-name composite format.</summary>
    private const string NameFormat = "{0} {1}";

    /// <summary>Checks the official sample's ordered converter pattern stays live.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrderedConverterTracksEveryChild()
    {
        var first = new TextBlock { Text = InitialFirstName };
        var last = new TextBlock { Text = InitialLastName };
        var converter = new NameConverter();
        var definition = CreateNameBinding(first, last, converter, LastNameFirstParameter);
        var target = new TextBlock();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        var initial = target.Text;
        first.Text = ChangedFirstName;
        var afterFirst = target.Text;
        last.Text = ChangedLastName;
        await Assert.That(initial).IsEqualTo("Cather, Willa");
        await Assert.That(afterFirst).IsEqualTo("Cather, Isak");
        await Assert.That(target.Text).IsEqualTo("Dinesen, Isak");
        await Assert.That(converter.LastTargetType).IsEqualTo(typeof(string));
        await Assert.That(converter.LastParameter).IsEqualTo(LastNameFirstParameter);
        await Assert.That(expression.BindingExpressions).Count().IsEqualTo(ChildBindingCount);
    }

    /// <summary>Checks format-only aggregation receives every ordered child value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringFormatCombinesChildrenWithoutAConverter()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var target = new TextBlock { DataContext = source };
        var definition = new MultiBinding { StringFormat = "{0} · {1}" };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)));
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)));
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        source.FirstName = ChangedFirstName;
        source.LastName = ChangedLastName;
        await Assert.That(target.Text).IsEqualTo("Isak · Dinesen");
        await Assert.That(ReferenceEquals(BindingOperations.GetMultiBinding(target, TextBlock.TextProperty), definition)).IsTrue();
        await Assert.That(ReferenceEquals(BindingOperations.GetMultiBindingExpression(target, TextBlock.TextProperty), expression)).IsTrue();
        await Assert.That(BindingOperations.GetBinding(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)).IsNull();
    }

    /// <summary>Checks parent target policies run in converter, format, null and fallback order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentTargetPoliciesPreserveSentinelsAndFallback()
    {
        var source = new TextBlock { Text = InitialFirstName };
        var target = new TextBlock { Text = InitialLastName };
        var doNothing = new MultiBinding { Converter = new SentinelConverter(Binding.DoNothing) };
        doNothing.Bindings.Add(new Binding(nameof(TextBlock.Text)) { Source = source });
        using var retained = target.SetBinding(TextBlock.TextProperty, doNothing);
        var retainedValue = target.Text;
        var fallback = new MultiBinding
        {
            Converter = new SentinelConverter(DependencyProperty.UnsetValue),
            StringFormat = "<{0}>",
            FallbackValue = FallbackText,
        };
        fallback.Bindings.Add(new Binding(nameof(TextBlock.Text)) { Source = source });
        using var replaced = target.SetBinding(TextBlock.TextProperty, fallback);
        await Assert.That(retainedValue).IsEqualTo(InitialLastName);
        await Assert.That(target.Text).IsEqualTo(FallbackText);
    }

    /// <summary>Checks child fallback, conversion and null replacement precede parent aggregation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildPoliciesFeedTheParentConverter()
    {
        var source = new PersonSource { FirstName = null, LastName = InitialLastName };
        var converter = new NameConverter();
        var definition = new MultiBinding { Converter = converter };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source, TargetNullValue = "Unknown" });
        definition.Bindings.Add(new Binding("Child.Name") { Source = new FallbackSource(), FallbackValue = InitialLastName });
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(target.Text).IsEqualTo("Unknown Cather");
        await Assert.That(converter.LastValues).IsEquivalentTo([(object)"Unknown", InitialLastName]);
    }

    /// <summary>Checks unsupported source-writing admission leaves an existing binding untouched.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedModeDoesNotRetireExistingBinding()
    {
        var source = new TextBlock { Text = InitialFirstName };
        var target = new TextBlock();
        using var existing = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = source });
        var unsupported = new MultiBinding { Mode = BindingMode.TwoWay, StringFormat = "{0}" };
        unsupported.Bindings.Add(new Binding(nameof(TextBlock.Text)) { Source = source });
        await Assert.That(() => target.SetBinding(TextBlock.TextProperty, unsupported)).Throws<NotSupportedException>();
        await Assert.That(ReferenceEquals(target.GetBindingExpression(TextBlock.TextProperty), existing)).IsTrue();
        await Assert.That(target.Text).IsEqualTo(InitialFirstName);
    }

    /// <summary>Checks the content collection enforces WPF's direct-child and sealing rules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildCollectionRejectsNestedDefinitionsAndMutationAfterAttach()
    {
        var definition = new MultiBinding { StringFormat = "{0}" };
        await Assert.That(() => definition.Bindings.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => definition.Bindings.Add(new MultiBinding())).Throws<NotSupportedException>();
        definition.Bindings.Add(new Binding());
        using var expression = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(() => definition.Bindings.Add(new Binding())).Throws<InvalidOperationException>();
        await Assert.That(definition.ShouldSerializeBindings()).IsTrue();
    }

    /// <summary>Checks context replacement re-resolves every child under the same aggregate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataContextReplacementRefreshesAllChildren()
    {
        var target = new TextBlock { DataContext = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName } };
        var definition = new MultiBinding { StringFormat = NameFormat };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)));
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)));
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        target.DataContext = new PersonSource { FirstName = ChangedFirstName, LastName = ChangedLastName };
        await Assert.That(target.Text).IsEqualTo("Isak Dinesen");
    }

    /// <summary>Checks a format-only aggregate treats an unavailable child as parent fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormatOnlyUnavailableChildUsesParentFallback()
    {
        var definition = new MultiBinding { StringFormat = "{0}", FallbackValue = FallbackText };
        definition.Bindings.Add(new Binding("Child.Name") { Source = new FallbackSource() });
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(target.Text).IsEqualTo(FallbackText);
    }

    /// <summary>Lets a direct missing child member activate the parent aggregate fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingChildMemberUsesParentFallback()
    {
        var definition = new MultiBinding { StringFormat = NameFormat, FallbackValue = FallbackText };
        definition.Bindings.Add(new Binding("MissingName") { Source = new PersonSource() });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName))
        {
            Source = new PersonSource { LastName = InitialLastName },
        });
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(target.Text).IsEqualTo(FallbackText);
    }

    /// <summary>Checks a child one-time binding remains stable until an explicit target refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildOneTimeModeRetainsItsTransferredValue()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var definition = new MultiBinding { StringFormat = NameFormat };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source, Mode = BindingMode.OneTime });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Source = source });
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        source.FirstName = ChangedFirstName;
        source.LastName = ChangedLastName;
        var retained = target.Text;
        expression.UpdateTarget();
        await Assert.That(retained).IsEqualTo("Willa Dinesen");
        await Assert.That(target.Text).IsEqualTo("Isak Dinesen");
    }

    /// <summary>Checks converter callbacks can retire the aggregate without obsolete retry loops.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterRetirementStopsTheObsoleteTransfer()
    {
        var source = new TextBlock { Text = InitialFirstName };
        var target = new TextBlock();
        var converter = new CallbackMultiConverter(() => BindingOperations.ClearBinding(target, TextBlock.TextProperty));
        var definition = new MultiBinding { Converter = converter };
        definition.Bindings.Add(new Binding(nameof(TextBlock.Text)) { Source = source });
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(BindingOperations.GetMultiBindingExpression(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(converter.CallCount).IsEqualTo(1);
        await Assert.That(() => expression.UpdateTarget()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks source getter reentry cannot leave an unowned child subscription alive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetterRetirementReleasesPartiallyConstructedChildren()
    {
        var source = new ReentrantSource();
        var target = new TextBlock();
        source.OnRead = () => BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        var definition = new MultiBinding { StringFormat = "{0}" };
        definition.Bindings.Add(new Binding(nameof(ReentrantSource.Value)) { Source = source });
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(source.SubscriberCount).IsEqualTo(0);
        await Assert.That(BindingOperations.GetMultiBindingExpression(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(() => expression.UpdateTarget()).Throws<InvalidOperationException>();
    }

    /// <summary>Creates the official sample's converter-backed binding.</summary>
    /// <param name="first">The first-name source.</param>
    /// <param name="last">The last-name source.</param>
    /// <param name="converter">The aggregate converter.</param>
    /// <param name="parameter">The converter parameter.</param>
    /// <returns>The configured definition.</returns>
    private static MultiBinding CreateNameBinding(TextBlock first, TextBlock last, IMultiValueConverter converter, object parameter)
    {
        var definition = new MultiBinding { Converter = converter, ConverterParameter = parameter };
        definition.Bindings.Add(new Binding(nameof(TextBlock.Text)) { Source = first });
        definition.Bindings.Add(new Binding(nameof(TextBlock.Text)) { Source = last });
        return definition;
    }

    /// <summary>Combines names in normal or surname-first order.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <summary>Gets the last ordered values.</summary>
        public object[] LastValues { get; private set; } = [];

        /// <summary>Gets the last requested target type.</summary>
        public Type? LastTargetType { get; private set; }

        /// <summary>Gets the last converter parameter.</summary>
        public object? LastParameter { get; private set; }

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            LastValues = [.. values];
            LastTargetType = targetType;
            LastParameter = parameter;
            return Equals(parameter, LastNameFirstParameter) ? $"{values[1]}, {values[0]}" : $"{values[0]} {values[1]}";
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Returns one aggregate transfer sentinel.</summary>
    /// <param name="result">The converter result.</param>
    private sealed class SentinelConverter(object result) : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) => result;

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Runs one application callback during aggregate conversion.</summary>
    /// <param name="callback">The retiring callback.</param>
    private sealed class CallbackMultiConverter(Action callback) : IMultiValueConverter
    {
        /// <summary>Gets the number of conversion attempts.</summary>
        public int CallCount { get; private set; }

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            CallCount++;
            callback();
            return InitialFirstName;
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Supplies an unavailable nested source without an invalid path declaration.</summary>
    private sealed class FallbackSource
    {
        /// <summary>Gets the unresolved child.</summary>
        public PersonSource? Child => null;
    }

    /// <summary>Counts subscriptions while allowing application reentry from a path getter.</summary>
    private sealed class ReentrantSource : INotifyPropertyChanged
    {
        /// <summary>The retained notification handlers.</summary>
        private PropertyChangedEventHandler? _propertyChanged;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _propertyChanged += value;
                SubscriberCount++;
            }

            remove
            {
                _propertyChanged -= value;
                SubscriberCount--;
            }
        }

        /// <summary>Gets or sets the callback invoked during the next property read.</summary>
        public Action? OnRead { get; set; }

        /// <summary>Gets the current subscriber count.</summary>
        public int SubscriberCount { get; private set; }

        /// <summary>Gets the source value while allowing a one-shot callback.</summary>
        public string Value
        {
            get
            {
                var callback = OnRead;
                OnRead = null;
                callback?.Invoke();
                return InitialFirstName;
            }
        }
    }

    /// <summary>Supplies independently notifying name values.</summary>
    private sealed class PersonSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(FirstName)));
            }
        }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(LastName)));
            }
        }
    }
}

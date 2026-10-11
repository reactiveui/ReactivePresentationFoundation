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

    /// <summary>The source-refreshed first-name value.</summary>
    private const string RefreshedFirstName = "Grace";

    /// <summary>The source-refreshed last-name value.</summary>
    private const string RefreshedLastName = "Hopper";

    /// <summary>The OneWayToSource first-name value.</summary>
    private const string SourceOnlyFirstName = "Dorothy";

    /// <summary>The OneWayToSource last-name value.</summary>
    private const string SourceOnlyLastName = "Vaughan";

    /// <summary>The initial numeric converter value.</summary>
    private const int InitialNumber = 17;

    /// <summary>The changed numeric converter value.</summary>
    private const int ChangedNumber = 42;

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

    /// <summary>Checks an editable aggregate writes every child source and remains live.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoWayPropertyChangedWritesEveryChildAndRetransfers()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var converter = new EditableNameConverter();
        var definition = CreateEditableNameBinding(source, converter, UpdateSourceTrigger.PropertyChanged);
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{ChangedFirstName}|{ChangedLastName}";
        var writtenFirst = source.FirstName;
        var writtenLast = source.LastName;
        var retainedExpression = ReferenceEquals(BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty), expression);
        source.FirstName = RefreshedFirstName;
        source.LastName = RefreshedLastName;

        await Assert.That(writtenFirst).IsEqualTo(ChangedFirstName);
        await Assert.That(writtenLast).IsEqualTo(ChangedLastName);
        await Assert.That(retainedExpression).IsTrue();
        await Assert.That(target.Text).IsEqualTo($"{RefreshedFirstName}|{RefreshedLastName}");
        await Assert.That(converter.ConvertBackCallCount).IsEqualTo(1);
        await Assert.That(converter.LastTargetTypes).IsEquivalentTo([typeof(string), typeof(string)]);
        await Assert.That(expression.IsDirty).IsFalse();
    }

    /// <summary>Checks explicit aggregate updates wait until the expression is requested to write.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoWayExplicitUpdateWaitsForRequest()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var definition = CreateEditableNameBinding(source, new EditableNameConverter(), UpdateSourceTrigger.Explicit);
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.SetCurrentValue(TextBox.TextProperty, $"{ChangedFirstName}|{ChangedLastName}");
        var beforeFirst = source.FirstName;
        var beforeLast = source.LastName;
        expression.UpdateSource();

        await Assert.That(beforeFirst).IsEqualTo(InitialFirstName);
        await Assert.That(beforeLast).IsEqualTo(InitialLastName);
        await Assert.That(source.FirstName).IsEqualTo(ChangedFirstName);
        await Assert.That(source.LastName).IsEqualTo(ChangedLastName);
    }

    /// <summary>Checks aggregate edits commit on lost focus when the target metadata selects that trigger.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoWayDefaultTriggerCommitsOnLostFocus()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var definition = CreateEditableNameBinding(source, new EditableNameConverter(), UpdateSourceTrigger.Default);
        var target = new TextBox();
        var other = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, definition);

        _ = target.Focus();
        target.SetCurrentValue(TextBox.TextProperty, $"{ChangedFirstName}|{ChangedLastName}");
        var beforeFirst = source.FirstName;
        var beforeLast = source.LastName;
        _ = other.Focus();

        await Assert.That(beforeFirst).IsEqualTo(InitialFirstName);
        await Assert.That(beforeLast).IsEqualTo(InitialLastName);
        await Assert.That(source.FirstName).IsEqualTo(ChangedFirstName);
        await Assert.That(source.LastName).IsEqualTo(ChangedLastName);
    }

    /// <summary>Checks reverse-transfer sentinels apply their distinct aggregate contracts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertBackSentinelsControlChildAndAggregateWrites()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var converter = new ReverseSentinelConverter();
        var definition = CreateEditableNameBinding(source, converter, UpdateSourceTrigger.Explicit);
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        converter.Results = [ChangedFirstName, Binding.DoNothing];
        target.SetCurrentValue(TextBox.TextProperty, "first-pass");
        expression.UpdateSource();
        var firstPassFirst = source.FirstName;
        var firstPassLast = source.LastName;

        converter.Results = [DependencyProperty.UnsetValue, ChangedLastName];
        target.SetCurrentValue(TextBox.TextProperty, "second-pass");
        expression.UpdateSource();

        await Assert.That(firstPassFirst).IsEqualTo(ChangedFirstName);
        await Assert.That(firstPassLast).IsEqualTo(InitialLastName);
        await Assert.That(source.FirstName).IsEqualTo(ChangedFirstName);
        await Assert.That(source.LastName).IsEqualTo(InitialLastName);
    }

    /// <summary>Checks converter result length follows WPF's smaller-count rule.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertBackLengthUsesOnlyAvailableChildSlots()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var converter = new ReverseSentinelConverter { Results = [ChangedFirstName] };
        var definition = CreateEditableNameBinding(source, converter, UpdateSourceTrigger.Explicit);
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = "short";
        expression.UpdateSource();
        var shortFirst = source.FirstName;
        var shortLast = source.LastName;

        converter.Results = [RefreshedFirstName, RefreshedLastName, DependencyProperty.UnsetValue];
        target.Text = "long";
        expression.UpdateSource();

        await Assert.That(shortFirst).IsEqualTo(ChangedFirstName);
        await Assert.That(shortLast).IsEqualTo(InitialLastName);
        await Assert.That(source.FirstName).IsEqualTo(RefreshedFirstName);
        await Assert.That(source.LastName).IsEqualTo(RefreshedLastName);
    }

    /// <summary>Checks all child conversions finish before the first source setter is called.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildConversionFailureAbortsEverySourceWrite()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var converter = new ReverseSentinelConverter { Results = [ChangedFirstName, ChangedLastName] };
        var definition = CreateEditableNameBinding(source, converter, UpdateSourceTrigger.Explicit);
        ((Binding)definition.Bindings[1]).Converter = new RejectingValueConverter();
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = "rejected";
        expression.UpdateSource();

        await Assert.That(source.FirstName).IsEqualTo(InitialFirstName);
        await Assert.That(source.LastName).IsEqualTo(InitialLastName);
    }

    /// <summary>Checks child direction controls each reverse write, including OneWayToSource.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildModesSelectReflectiveSources()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var definition = CreateEditableNameBinding(source, new EditableNameConverter(), UpdateSourceTrigger.PropertyChanged);
        ((Binding)definition.Bindings[0]).Mode = BindingMode.OneWay;
        ((Binding)definition.Bindings[1]).Mode = BindingMode.OneWayToSource;
        var target = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{ChangedFirstName}|{ChangedLastName}";

        await Assert.That(source.FirstName).IsEqualTo(InitialFirstName);
        await Assert.That(source.LastName).IsEqualTo(ChangedLastName);
    }

    /// <summary>Checks child Default resolves from target-property metadata, independently of the parent mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildDefaultModeUsesTargetMetadata()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var definition = CreateEditableNameBinding(source, new EditableNameConverter(), UpdateSourceTrigger.PropertyChanged);
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);

        target.Text = $"{ChangedFirstName}|{ChangedLastName}";

        await Assert.That(source.FirstName).IsEqualTo(InitialFirstName);
        await Assert.That(source.LastName).IsEqualTo(InitialLastName);
        await Assert.That(BindingOperations.GetMultiBindingExpression(target, TextBlock.TextProperty)).IsNotNull();
    }

    /// <summary>Checks a parent OneWayToSource binding owns initial and subsequent target-to-source transfer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneWayToSourcePreservesTargetAndSupportsExplicitTargetRefresh()
    {
        var source = new PersonSource { FirstName = InitialFirstName, LastName = InitialLastName };
        var definition = CreateEditableNameBinding(source, new EditableNameConverter(), UpdateSourceTrigger.PropertyChanged);
        definition.Mode = BindingMode.OneWayToSource;
        var target = new TextBox { Text = $"{ChangedFirstName}|{ChangedLastName}" };
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
        var initialReset = target.Text.Length == 0 && HasName(source, InitialFirstName, InitialLastName);

        target.Text = $"{SourceOnlyFirstName}|{SourceOnlyLastName}";
        var editWrite = HasName(source, SourceOnlyFirstName, SourceOnlyLastName);
        source.FirstName = RefreshedFirstName;
        source.LastName = RefreshedLastName;
        var ignoredSourceChange = target.Text == $"{SourceOnlyFirstName}|{SourceOnlyLastName}";
        expression.UpdateTarget();

        await Assert.That(initialReset).IsTrue();
        await Assert.That(ignoredSourceChange).IsTrue();
        await Assert.That(editWrite).IsTrue();
        await Assert.That(target.Text).IsEqualTo($"{RefreshedFirstName}|{RefreshedLastName}");
        await Assert.That(ReferenceEquals(BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty), expression)).IsTrue();
    }

    /// <summary>Checks the parent converter receives the target property type for a custom child converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomChildConverterUsesAggregateTargetTypeMetadata()
    {
        var source = new NumericSource { Value = InitialNumber };
        var parentConverter = new RecordingSingleValueConverter();
        var childConverter = new IntegerTextConverter();
        var definition = new MultiBinding
        {
            Converter = parentConverter,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        };
        definition.Bindings.Add(new Binding(nameof(NumericSource.Value))
        {
            Source = source,
            Converter = childConverter,
            Mode = BindingMode.TwoWay,
        });
        var target = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, definition);

        target.Text = ChangedNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);

        await Assert.That(parentConverter.LastTargetTypes).IsEquivalentTo([typeof(string)]);
        await Assert.That(childConverter.LastConvertBackTargetType).IsEqualTo(typeof(int));
        await Assert.That(source.Value).IsEqualTo(ChangedNumber);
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

    /// <summary>Creates an editable aggregate over both person-name properties.</summary>
    /// <param name="source">The source model.</param>
    /// <param name="converter">The aggregate converter.</param>
    /// <param name="trigger">The parent source-update trigger.</param>
    /// <returns>The configured definition.</returns>
    private static MultiBinding CreateEditableNameBinding(PersonSource source, IMultiValueConverter converter, UpdateSourceTrigger trigger)
    {
        var definition = new MultiBinding
        {
            Converter = converter,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = trigger,
        };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Source = source });
        return definition;
    }

    /// <summary>Checks a source name without exposing binding side effects to static flow analysis.</summary>
    /// <param name="source">The source to inspect.</param>
    /// <param name="firstName">The expected first name.</param>
    /// <param name="lastName">The expected last name.</param>
    /// <returns>Whether both values match.</returns>
    private static bool HasName(PersonSource source, string firstName, string lastName) =>
        source.FirstName == firstName && source.LastName == lastName;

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

    /// <summary>Combines and splits an editable name while recording reverse conversion.</summary>
    private sealed class EditableNameConverter : IMultiValueConverter
    {
        /// <summary>Gets the reverse conversion count.</summary>
        public int ConvertBackCallCount { get; private set; }

        /// <summary>Gets the most recent ordered source types.</summary>
        public Type[] LastTargetTypes { get; private set; } = [];

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            ConvertBackCallCount++;
            LastTargetTypes = [.. targetTypes];
            var parts = ((string)value).Split('|', ChildBindingCount);
            return parts.Length == ChildBindingCount ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }

    /// <summary>Returns configurable per-child reverse-transfer results.</summary>
    private sealed class ReverseSentinelConverter : IMultiValueConverter
    {
        /// <summary>Gets or sets the ordered reverse-transfer results.</summary>
        public object[] Results { get; set; } = [];

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => Results;
    }

    /// <summary>Rejects every reverse conversion.</summary>
    private sealed class RejectingValueConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => DependencyProperty.UnsetValue;
    }

    /// <summary>Records the parent reverse-conversion target types for one child.</summary>
    private sealed class RecordingSingleValueConverter : IMultiValueConverter
    {
        /// <summary>Gets the most recent target-type array.</summary>
        public Type[] LastTargetTypes { get; private set; } = [];

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
        {
            LastTargetTypes = [.. targetTypes];
            return [value];
        }
    }

    /// <summary>Converts an integer child to and from its aggregate text representation.</summary>
    private sealed class IntegerTextConverter : IValueConverter
    {
        /// <summary>Gets the most recent reverse-conversion target type.</summary>
        public Type? LastConvertBackTargetType { get; private set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
            ((int)value).ToString(culture);

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            LastConvertBackTargetType = targetType;
            return int.Parse((string)value, culture);
        }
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

    /// <summary>Supplies one notifying numeric value.</summary>
    private sealed class NumericSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the numeric value.</summary>
        public int Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }
}

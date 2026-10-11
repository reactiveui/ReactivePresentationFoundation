// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies binding expression tests.</summary>
public sealed class BindingExpressionTests
{
    /// <summary>The background text used in binding assertions.</summary>
    private const string BackgroundText = "background";

    /// <summary>The changed text used in binding assertions.</summary>
    private const string ChangedText = "changed";

    /// <summary>The Text used in binding assertions.</summary>
    private const string TextText = "Text";

    /// <summary>The initial text used in binding assertions.</summary>
    private const string InitialText = "initial";

    /// <summary>The initial numeric binding value.</summary>
    private const int InitialNumber = 42;

    /// <summary>The updated numeric binding value.</summary>
    private const int UpdatedNumber = 130;

    /// <summary>A grouped numeric value accepted by WPF's reverse parser.</summary>
    private const int GroupedNumber = 1234;

    /// <summary>The culture-formatted grouped numeric text.</summary>
    private const string GroupedNumberText = "1,234";

    /// <summary>The culture-sensitive decimal binding value.</summary>
    private const decimal DecimalNumber = 1.5M;

    /// <summary>The culture-sensitive double target value.</summary>
    private const double WidthNumber = 12.5D;

    /// <summary>The fallback used after an unavailable default conversion.</summary>
    private const double ConversionFallback = 7D;

    /// <summary>Verifies native dependency property binding updates and disposes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeDependencyPropertyBindingUpdatesAndDisposes()
    {
        var source = new TextBlock
        {
            Text = InitialText
        };
        var target = new TextBlock();
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding(TextText) { Source = source });
        var initial = target.Text;
        source.SetValue(TextBlock.TextProperty, ChangedText);
        var changed = target.Text;
        binding.Dispose();
        source.Text = "detached";
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(target.Text).IsEqualTo(ChangedText);
    }

    /// <summary>Verifies data context replacement detaches previous notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DataContextReplacementDetachesPreviousNotifications()
    {
        var first = new Model
        {
            Text = "first"
        };
        var second = new Model
        {
            Text = "second"
        };
        var target = new TextBlock
        {
            DataContext = first
        };
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding(TextText));
        first.Text = "updated";
        var updated = target.Text;
        target.DataContext = second;
        first.Text = "stale";
        var replaced = target.Text;
        second.Text = "current";
        var current = target.Text;
        binding.Dispose();
        await Assert.That(updated).IsEqualTo("updated");
        await Assert.That(replaced).IsEqualTo("second");
        await Assert.That(current).IsEqualTo("current");
    }

    /// <summary>Applies WPF's default numeric-to-string conversion without an application converter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultConversionFormatsNumericSourceForStringTarget()
    {
        var source = new NumericModel { Number = InitialNumber };
        var target = new TextBlock();

        using var binding = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(NumericModel.Number)) { Source = source });

        await Assert.That(target.Text).IsEqualTo("42");
    }

    /// <summary>Applies WPF's default string-to-numeric conversion and ignores unavailable proposals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultConversionUpdatesNumericSourceFromStringTarget()
    {
        var source = new NumericModel { Number = InitialNumber };
        var target = new TextBox();
        using var binding = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NumericModel.Number))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ConverterCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US"),
        });

        target.Text = "130";
        binding.UpdateSource();
        var accepted = source.Number;
        target.Text = "not-a-number";
        binding.UpdateSource();
        var rejected = source.Number;
        var conversionError = binding.ValidationError;
        target.Text = GroupedNumberText;
        binding.UpdateSource();

        await Assert.That(accepted).IsEqualTo(UpdatedNumber);
        await Assert.That(rejected).IsEqualTo(UpdatedNumber);
        await Assert.That(conversionError).IsNotNull();
        await Assert.That(conversionError!.RuleInError.GetType().Name).IsEqualTo("ConversionValidationRule");
        await Assert.That(source.Number).IsEqualTo(GroupedNumber);
        await Assert.That(target.Text).IsEqualTo(GroupedNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(binding.ValidationError).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Honors the binding culture, enum parsing, and fallback policy during default conversion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultConversionUsesCultureEnumsAndFallback()
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        var source = new NumericModel { Amount = DecimalNumber, Text = "12,5", State = nameof(Visibility.Collapsed) };
        var text = new TextBlock();
        var width = new Border();
        var visibility = new Border();
        var fallback = new Border();

        using var textBinding = text.SetBinding(TextBlock.TextProperty, new Binding(nameof(NumericModel.Amount)) { Source = source, ConverterCulture = culture });
        using var widthBinding = width.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(NumericModel.Text)) { Source = source, ConverterCulture = culture });
        using var visibilityBinding = visibility.SetBinding(UIElement.VisibilityProperty, new Binding(nameof(NumericModel.State)) { Source = source });
        using var fallbackBinding = fallback.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(NumericModel.State))
        {
            Source = source,
            FallbackValue = ConversionFallback,
        });

        await Assert.That(text.Text).IsEqualTo("1,5");
        await Assert.That(width.Width).IsEqualTo(WidthNumber);
        await Assert.That(visibility.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(fallback.Width).IsEqualTo(ConversionFallback);
    }

    /// <summary>Treats a missing source member as unavailable so the binding fallback can apply.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingSourceMemberUsesFallback()
    {
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("MissingMember")
        {
            Source = new NumericModel(),
            FallbackValue = ChangedText,
        });

        await Assert.That(target.Text).IsEqualTo(ChangedText);
    }

    /// <summary>Uses custom TypeConverters, preserves null results, and follows EnumConverter contracts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultConversionUsesTypeConvertersAndEnumContracts()
    {
        var source = new ConversionModel();
        var label = new TextBlock();
        var nullTarget = new NullableStringElement();
        var numericEnum = new Border();
        var flagTarget = new FlagElement();

        using var labelBinding = label.SetBinding(TextBlock.TextProperty, new Binding(nameof(ConversionModel.Label)) { Source = source });
        using var nullBinding = nullTarget.SetBinding(NullableStringElement.ValueProperty, new Binding(nameof(ConversionModel.NullLabel))
        {
            Source = source,
            FallbackValue = "fallback",
        });
        using var enumBinding = numericEnum.SetBinding(UIElement.VisibilityProperty, new Binding(nameof(ConversionModel.NumericEnum))
        {
            Source = source,
            FallbackValue = Visibility.Collapsed,
        });
        using var flagsBinding = flagTarget.SetBinding(FlagElement.ValueProperty, new Binding(nameof(ConversionModel.FlagParts)) { Source = source });

        await Assert.That(label.Text).IsEqualTo("converted:alpha");
        await Assert.That(nullTarget.Value).IsNull();
        await Assert.That(numericEnum.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(flagTarget.Value).IsEqualTo(
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Multiline);
    }

    /// <summary>Chains WPF's default conversion after an explicit converter returns an incompatible value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitConverterResultsReceiveDefaultConversion()
    {
        var source = new NumericModel { Number = InitialNumber };
        var target = new TextBox();
        using var binding = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NumericModel.Number))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = new PassthroughConverter(),
            ConverterCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US"),
        });

        var initial = target.Text;
        target.Text = GroupedNumberText;
        binding.UpdateSource();

        await Assert.That(initial).IsEqualTo("42");
        await Assert.That(source.Number).IsEqualTo(GroupedNumber);
        await Assert.That(binding.ValidationError).IsNull();
    }

    /// <summary>Verifies background notifications queue to owner and disposed bindings ignore queued work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BackgroundNotificationsQueueToOwnerAndDisposedBindingsIgnoreQueuedWork()
    {
        var model = new Model
        {
            Text = InitialText
        };
        var target = new TextBlock();
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding(TextText) { Source = model });
        var thread = new Thread(() => model.Text = BackgroundText);
        thread.Start();
        thread.Join();
        var beforePump = target.Text;
        target.Dispatcher.Pump();
        var afterPump = target.Text;
        var next = new Thread(() => model.Text = "ignored");
        next.Start();
        next.Join();
        binding.Dispose();
        target.Dispatcher.Pump();
        var afterDispose = target.Text;
        await Assert.That(beforePump).IsEqualTo(InitialText);
        await Assert.That(afterPump).IsEqualTo(BackgroundText);
        await Assert.That(afterDispose).IsEqualTo(BackgroundText);
    }

    /// <summary>A custom value whose converter owns string formatting.</summary>
    [TypeConverter(typeof(ConvertedLabelConverter))]
    public sealed class ConvertedLabel
    {
        /// <summary>Initializes a new instance of the <see cref="ConvertedLabel"/> class.</summary>
        /// <param name="value">The value exposed to the converter.</param>
        public ConvertedLabel(string value) => Value = value;

        /// <summary>Gets the value exposed to the converter.</summary>
        public string Value { get; }
    }

    /// <summary>Converts <see cref="ConvertedLabel"/> values to distinctive text.</summary>
    public sealed class ConvertedLabelConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
            destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType) =>
            destinationType == typeof(string) && value is ConvertedLabel label
                ? $"converted:{label.Value}"
                : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>A custom value whose TypeConverter successfully returns null.</summary>
    [TypeConverter(typeof(NullLabelConverter))]
    public sealed class NullLabel
    {
        /// <summary>Gets a marker that makes the deliberate test type nonempty.</summary>
        public bool ConvertsToNull => true;
    }

    /// <summary>Returns a legitimate null string conversion.</summary>
    public sealed class NullLabelConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
            destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType) =>
            destinationType == typeof(string) ? null : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Provides property notifications for binding tests.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <summary>Occurs when model text changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the model text and notifies listeners.</summary>
        public string Text
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Text)));
            }
        } = string.Empty;
    }

    /// <summary>Provides a numeric source for default-conversion tests.</summary>
    private sealed class NumericModel
    {
        /// <summary>Gets or sets the numeric value.</summary>
        public int Number { get; set; }

        /// <summary>Gets or sets the decimal value.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the convertible text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the enum or invalid conversion text.</summary>
        public string State { get; set; } = string.Empty;
    }

    /// <summary>Provides values that exercise TypeConverter and EnumConverter behavior.</summary>
    private sealed class ConversionModel
    {
        /// <summary>Gets a custom value with a string converter.</summary>
        public ConvertedLabel Label { get; } = new("alpha");

        /// <summary>Gets a custom value whose successful conversion result is null.</summary>
        public NullLabel NullLabel { get; } = new();

        /// <summary>Gets a numeric value that EnumConverter must reject.</summary>
        public int NumericEnum { get; } = 1;

        /// <summary>Gets flag parts that EnumConverter combines.</summary>
        public Enum[] FlagParts { get; } =
            [System.Text.RegularExpressions.RegexOptions.IgnoreCase, System.Text.RegularExpressions.RegexOptions.Multiline];
    }

    /// <summary>Provides a nullable string dependency-property target.</summary>
    private sealed class NullableStringElement : FrameworkElement
    {
        /// <summary>Identifies the nullable string property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(string),
            typeof(NullableStringElement),
            new FrameworkPropertyMetadata("default"));

        /// <summary>Gets the converted value.</summary>
        internal string? Value => (string?)GetValue(ValueProperty);
    }

    /// <summary>Provides an enum dependency-property target.</summary>
    private sealed class FlagElement : FrameworkElement
    {
        /// <summary>Identifies the flag property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(System.Text.RegularExpressions.RegexOptions),
            typeof(FlagElement),
            new FrameworkPropertyMetadata(System.Text.RegularExpressions.RegexOptions.None));

        /// <summary>Gets the converted flags.</summary>
        internal System.Text.RegularExpressions.RegexOptions Value =>
            (System.Text.RegularExpressions.RegexOptions)GetValue(ValueProperty)!;
    }

    /// <summary>Returns values unchanged so the binding's chained default converter must finish the assignment.</summary>
    private sealed class PassthroughConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }
}

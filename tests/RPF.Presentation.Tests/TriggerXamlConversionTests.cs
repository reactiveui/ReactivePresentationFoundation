// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Xaml;
using DependsOnAttribute = System.Windows.Markup.DependsOnAttribute;

namespace RPF.Presentation.Tests;

/// <summary>Checks Trigger's declared XAML metadata and deferred conversion lifecycle.</summary>
public sealed class TriggerXamlConversionTests
{
    /// <summary>The presentation and XAML namespaces for public-reader tests.</summary>
    private const string Namespaces =
        "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
        "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

    /// <summary>The converted dependency property value.</summary>
    private const double ExpectedWidth = 25D;

    /// <summary>The count of Value dependency metadata entries.</summary>
    private const int DependencyCount = 2;

    /// <summary>The retained deferred service field name.</summary>
    private const string ServiceProviderField = "_serviceProvider";

    /// <summary>The retained deferred culture field name.</summary>
    private const string CultureField = "_cultureInfoForTypeConverter";

    /// <summary>The pending raw value field name.</summary>
    private const string PendingValueField = "_unresolvedValue";

    /// <summary>The named source used by deferred conversion assertions.</summary>
    private const string SourcePart = "part";

    /// <summary>New triggers retain canonical defaults and share their inherited setter collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndDeclaredCollectionMatchContract()
    {
        var trigger = new Trigger();
        var setters = typeof(Trigger).GetProperty(
            nameof(Trigger.Setters),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(trigger.Property).IsNull();
        await Assert.That(trigger.SourceName).IsNull();
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(trigger.Setters).IsSameReferenceAs(((TriggerBase)trigger).Setters);
        await Assert.That(setters.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility)
            .IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(typeof(ISupportInitialize).IsAssignableFrom(typeof(Trigger))).IsTrue();
        await Assert.That(typeof(IAddChild).IsAssignableFrom(typeof(Trigger))).IsTrue();
        await Assert.That(typeof(Trigger).GetCustomAttribute<ContentPropertyAttribute>()?.Name)
            .IsEqualTo(nameof(Trigger.Setters));
        var converter = typeof(Trigger).GetCustomAttribute<XamlSetTypeConverterAttribute>();
        await Assert.That(converter?.XamlSetTypeConverterHandler)
            .IsEqualTo(nameof(Trigger.ReceiveTypeConverter));
    }

    /// <summary>Canonical reference members retain oblivious nullable annotations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicReferenceMembersRetainObliviousNullability()
    {
        var context = new NullabilityInfoContext();
        var property = typeof(Trigger).GetProperty(nameof(Trigger.Property))!;
        var value = typeof(Trigger).GetProperty(nameof(Trigger.Value))!;
        var source = typeof(Trigger).GetProperty(nameof(Trigger.SourceName))!;
        var receiver = typeof(Trigger).GetMethod(nameof(Trigger.ReceiveTypeConverter))!;
        await Assert.That(context.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(value).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(value).WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(source).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(source).WriteState).IsEqualTo(NullabilityState.Unknown);
        foreach (var parameter in receiver.GetParameters())
        {
            await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Property and SourceName publish the canonical ambient and localization metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConditionMembersPublishAmbientMetadata()
    {
        var property = typeof(Trigger).GetProperty(nameof(Trigger.Property))!;
        var source = typeof(Trigger).GetProperty(nameof(Trigger.SourceName))!;
        var localization = property.GetCustomAttribute<LocalizabilityAttribute>()!;
        await Assert.That(property.GetCustomAttribute<AmbientAttribute>()).IsNotNull();
        await Assert.That(source.GetCustomAttribute<AmbientAttribute>()).IsNotNull();
        var defaultValue = source.GetCustomAttribute<DefaultValueAttribute>();
        await Assert.That(defaultValue).IsNotNull();
        await Assert.That(defaultValue!.Value).IsNull();
        await Assert.That(localization.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(localization.Modifiability).IsEqualTo(Modifiability.Unmodifiable);
        await Assert.That(localization.Readability).IsEqualTo(Readability.Unreadable);
    }

    /// <summary>Value declares both conversion dependencies and the canonical destination converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValuePublishesDeferredConverterMetadata()
    {
        var value = typeof(Trigger).GetProperty(nameof(Trigger.Value))!;
        var dependencies = value.GetCustomAttributes(typeof(DependsOnAttribute), inherit: true);
        var localization = value.GetCustomAttribute<LocalizabilityAttribute>()!;
        await Assert.That(dependencies.Length).IsEqualTo(DependencyCount);
        await Assert.That(((DependsOnAttribute)dependencies[0]).Name).IsEqualTo(nameof(Trigger.Property));
        await Assert.That(((DependsOnAttribute)dependencies[1]).Name).IsEqualTo(nameof(Trigger.SourceName));
        await Assert.That(value.GetCustomAttribute<TypeConverterAttribute>()?.ConverterTypeName)
            .IsEqualTo(typeof(SetterTriggerConditionValueConverter).AssemblyQualifiedName);
        await Assert.That(localization.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(localization.Readability).IsEqualTo(Readability.Unreadable);
    }

    /// <summary>Trigger conditions accept null properties, read-only identities, null values and UnsetValue.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AssignmentsRetainCanonicalSentinelsAndReadOnlyProperties()
    {
        var trigger = new Trigger { Property = MemberTarget.ReadOnlyValueProperty, Value = new NullExtension() };
        await Assert.That(trigger.Property).IsSameReferenceAs(MemberTarget.ReadOnlyValueProperty);
        await Assert.That(trigger.Value).IsNull();
        trigger.Property = null!;
        trigger.Value = DependencyProperty.UnsetValue;
        await Assert.That(trigger.Property).IsNull();
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        trigger.Value = null!;
        await Assert.That(trigger.Value).IsNull();
    }

    /// <summary>Unsupported markup extensions and expression instances fail at assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConditionRejectsMarkupExtensionsAndExpressions()
    {
        var trigger = new Trigger();
        var expression = RuntimeHelpers.GetUninitializedObject(typeof(Expression));
        var markup = await Assert.That(() => trigger.Value = new DynamicResourceExtension("resource"))
            .Throws<ArgumentException>();
        await Assert.That(() => trigger.Value = new Binding("Name")).Throws<ArgumentException>();
        var invalidExpression = await Assert.That(() => trigger.Value = expression).Throws<ArgumentException>();
        await Assert.That(markup!.Message).IsEqualTo("'DynamicResourceExtension' is not a valid trigger condition.");
        await Assert.That(markup.ParamName).IsNull();
        await Assert.That(invalidExpression!.Message).IsEqualTo("Expression type is not a valid trigger condition.");
        await Assert.That(invalidExpression.ParamName).IsNull();
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>The public XML reader resolves Value text after Property even when Value is first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicReaderConvertsValueBeforePropertyAndAddsImplicitSetters()
    {
        var style = (Style)System.Windows.Markup.XamlReader.Parse(
            $"<Style {Namespaces} TargetType='{{x:Type FrameworkElement}}'><Style.Triggers>" +
            "<Trigger Value='25' Property='Width'><Setter Property='Height' Value='25'/></Trigger>" +
            "</Style.Triggers></Style>");
        var trigger = (Trigger)style.Triggers[0];
        await Assert.That(trigger.Property).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That(trigger.Value).IsTypeOf<double>();
        await Assert.That((double)trigger.Value).IsEqualTo(ExpectedWidth);
        await Assert.That(trigger.Setters.Count).IsEqualTo(1);
        await Assert.That(((Setter)trigger.Setters[0]).Property).IsSameReferenceAs(FrameworkElement.HeightProperty);
    }

    /// <summary>A later SourceName identifies the named child's owner instead of the template target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicReaderResolvesValueThenPropertyThenNamedSource()
    {
        var template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            $"<ControlTemplate {Namespaces} TargetType='{{x:Type Control}}'><TextBlock x:Name='part'/>" +
            "<ControlTemplate.Triggers><Trigger Value='ready' Property='Text' SourceName='part'/>" +
            "</ControlTemplate.Triggers></ControlTemplate>");
        var trigger = (Trigger)template.Triggers[0];
        await Assert.That(trigger.Property).IsSameReferenceAs(TextBlock.TextProperty);
        await Assert.That(trigger.SourceName).IsEqualTo(SourcePart);
        await Assert.That(trigger.Value).IsEqualTo((object)"ready");
    }

    /// <summary>A wrong receiver fails before event arguments, including when both are null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReceiverValidatesTargetBeforeEventArguments()
    {
        var wrong = await Assert.That(static () => Trigger.ReceiveTypeConverter(new(), null!))
            .Throws<ArgumentNullException>();
        var missing = await Assert.That(static () => Trigger.ReceiveTypeConverter(null!, null!))
            .Throws<ArgumentNullException>();
        var args = await Assert.That(static () => Trigger.ReceiveTypeConverter(new Trigger(), null!))
            .Throws<ArgumentNullException>();
        await Assert.That(wrong!.ParamName).IsEqualTo("targetObject");
        await Assert.That(missing!.ParamName).IsEqualTo("targetObject");
        await Assert.That(args!.ParamName).IsEqualTo("eventArgs");
    }

    /// <summary>The receiver captures only condition members and initialization converts them in order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationCapturesThenResolvesPropertyBeforeValue()
    {
        var trigger = new Trigger();
        var context = new ConversionContext();
        var value = CreateAssignment(nameof(Trigger.Value), "25", context);
        var property = CreateAssignment(nameof(Trigger.Property), FrameworkElement.WidthProperty, context);
        var source = CreateAssignment(nameof(Trigger.SourceName), SourcePart, context);
        Trigger.ReceiveTypeConverter(trigger, value);
        Trigger.ReceiveTypeConverter(trigger, property);
        Trigger.ReceiveTypeConverter(trigger, source);
        ((ISupportInitialize)trigger).BeginInit();
        await Assert.That(value.Handled).IsTrue();
        await Assert.That(property.Handled).IsTrue();
        await Assert.That(source.Handled).IsFalse();
        await Assert.That(trigger.Property).IsNull();
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        ((ISupportInitialize)trigger).EndInit();
        await Assert.That(trigger.Property).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That((double)trigger.Value).IsEqualTo(ExpectedWidth);
        await Assert.That(ReadPending(trigger, ServiceProviderField)).IsNull();
        await Assert.That(ReadPending(trigger, CultureField)).IsNull();
        ((ISupportInitialize)trigger).EndInit();
        await Assert.That((double)trigger.Value).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Property failure clears its raw input and retains the pending value and services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedPropertyResolutionRetainsUnattemptedValueAndContext()
    {
        var trigger = new Trigger();
        var context = new ConversionContext();
        var property = CreateAssignment(nameof(Trigger.Property), new(), context);
        var value = CreateAssignment(nameof(Trigger.Value), ExpectedWidth, context);
        Trigger.ReceiveTypeConverter(trigger, property);
        Trigger.ReceiveTypeConverter(trigger, value);
        await Assert.That(() => ((ISupportInitialize)trigger).EndInit()).Throws<NotSupportedException>();
        await Assert.That(ReadPending(trigger, "_unresolvedProperty")).IsNull();
        await Assert.That(ReadPending(trigger, PendingValueField)).IsEqualTo((object)ExpectedWidth);
        await Assert.That(ReadPending(trigger, ServiceProviderField)).IsSameReferenceAs(context);
        await Assert.That(ReadPending(trigger, CultureField)).IsSameReferenceAs(CultureInfo.InvariantCulture);
        trigger.Property = FrameworkElement.WidthProperty;
        ((ISupportInitialize)trigger).EndInit();
        await Assert.That((double)trigger.Value).IsEqualTo(ExpectedWidth);
        await Assert.That(ReadPending(trigger, ServiceProviderField)).IsNull();
    }

    /// <summary>Value failure clears its raw input and retains services until successful initialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedValueConversionClearsRawValueBeforeLaterInitialization()
    {
        var trigger = new Trigger { Property = FrameworkElement.WidthProperty };
        var context = new ConversionContext();
        Trigger.ReceiveTypeConverter(trigger, CreateAssignment(nameof(Trigger.Value), "invalid-number", context));
        await Assert.That(() => ((ISupportInitialize)trigger).EndInit()).Throws<Exception>();
        await Assert.That(ReadPending(trigger, PendingValueField)).IsNull();
        await Assert.That(ReadPending(trigger, ServiceProviderField)).IsSameReferenceAs(context);
        await Assert.That(ReadPending(trigger, CultureField)).IsSameReferenceAs(CultureInfo.InvariantCulture);
        ((ISupportInitialize)trigger).EndInit();
        await Assert.That(ReadPending(trigger, ServiceProviderField)).IsNull();
        await Assert.That(ReadPending(trigger, CultureField)).IsNull();
    }

    /// <summary>The child interface accepts setters and whitespace and rejects unrelated content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildInterfaceRestrictsContentAndAcceptsCanonicalWhitespace()
    {
        var trigger = new Trigger();
        var child = (IAddChild)trigger;
        var setter = new Setter(FrameworkElement.WidthProperty, ExpectedWidth);
        child.AddChild(setter);
        child.AddText(null!);
        child.AddText(string.Empty);
        child.AddText(" \t\r\n\u2003");
        await Assert.That(trigger.Setters[0]).IsSameReferenceAs(setter);
        var missing = await Assert.That(() => child.AddChild(null!)).Throws<ArgumentNullException>();
        var wrong = await Assert.That(() => child.AddChild(new())).Throws<ArgumentException>();
        var text = await Assert.That(() => child.AddText("value")).Throws<ArgumentException>();
        await Assert.That(missing!.ParamName).IsEqualTo("o");
        await Assert.That(wrong!.ParamName).IsEqualTo("o");
        await Assert.That(wrong.Message.StartsWith(
            "Parameter is unexpected type 'System.Object'. Expected type is 'System.Windows.Setter'.",
            StringComparison.Ordinal)).IsTrue();
        await Assert.That(text!.Message)
            .IsEqualTo("'value' text cannot be added because text is not valid in this element.");
        await Assert.That(text.ParamName).IsNull();
    }

    /// <summary>SourceName observes the existing sealed trigger mutation guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SealedTriggerRejectsSourceNameMutation()
    {
        var trigger = new Trigger { Property = FrameworkElement.WidthProperty, Value = ExpectedWidth };
        var style = new Style(typeof(FrameworkElement));
        style.Triggers.Add(trigger);
        style.Seal();
        await Assert.That(() => trigger.SourceName = SourcePart).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a converter receiver invocation for a declared Trigger member.</summary>
    /// <param name="name">The receiving member name.</param>
    /// <param name="value">The raw assignment value.</param>
    /// <param name="context">The retained conversion services.</param>
    /// <returns>The receiver event arguments.</returns>
    private static XamlSetTypeConverterEventArgs CreateAssignment(
        string name,
        object value,
        ConversionContext context) =>
        new(
            context.SchemaContext.GetXamlType(typeof(Trigger)).GetMember(name),
            new TypeConverter(),
            value,
            context,
            CultureInfo.InvariantCulture);

    /// <summary>Reads deferred storage to verify failure cleanup and context retention.</summary>
    /// <param name="trigger">The initialized trigger.</param>
    /// <param name="name">The deferred field name.</param>
    /// <returns>The captured field value.</returns>
    private static object? ReadPending(Trigger trigger, string name) =>
        typeof(Trigger).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(trigger);

    /// <summary>Supplies the schema service needed for destination-aware value conversion.</summary>
    private sealed class ConversionContext : ITypeDescriptorContext, IXamlSchemaContextProvider
    {
        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext { get; } = new();

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlSchemaContextProvider) ? this : null;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}

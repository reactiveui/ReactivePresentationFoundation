// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks Condition receiver dispatch and ordered deferred initialization cleanup.</summary>
public sealed class ConditionDeferredInitializationTests
{
    /// <summary>The converted dimension used by deferred assignments.</summary>
    private const double Dimension = 25D;

    /// <summary>The canonical argument name for receiver targets.</summary>
    private const string TargetParameter = "targetObject";

    /// <summary>The pending raw property field.</summary>
    private const string PropertyField = "_unresolvedProperty";

    /// <summary>The pending raw value field.</summary>
    private const string ValueField = "_unresolvedValue";

    /// <summary>The retained conversion services field.</summary>
    private const string ServiceField = "_serviceProvider";

    /// <summary>The retained conversion culture field.</summary>
    private const string CultureField = "_cultureInfoForTypeConverter";

    /// <summary>Markup receiver null arguments are validated before ignoring unrelated target types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupReceiverValidatesNullArgumentsInCanonicalOrder()
    {
        var context = new ConversionContext();
        var assignment = CreateMarkup(nameof(Condition.Binding), new Binding(), context);
        var target = await Assert.That(static () => Condition.ReceiveMarkupExtension(null!, null!))
            .Throws<ArgumentNullException>();
        var args = await Assert.That(static () => Condition.ReceiveMarkupExtension(new(), null!))
            .Throws<ArgumentNullException>();
        Condition.ReceiveMarkupExtension(new(), assignment);
        await Assert.That(target!.ParamName).IsEqualTo(TargetParameter);
        await Assert.That(args!.ParamName).IsEqualTo("eventArgs");
        await Assert.That(assignment.Handled).IsFalse();
    }

    /// <summary>The markup receiver captures only a BindingBase extension assigned to Binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupReceiverCapturesOnlyBindingDeclarations()
    {
        var condition = new Condition();
        var context = new ConversionContext();
        var binding = new Binding();
        var accepted = CreateMarkup(nameof(Condition.Binding), binding, context);
        var wrongMember = CreateMarkup(nameof(Condition.Value), binding, context);
        var wrongExtension = CreateMarkup(nameof(Condition.Binding), new NullExtension(), context);
        Condition.ReceiveMarkupExtension(condition, wrongMember);
        Condition.ReceiveMarkupExtension(condition, wrongExtension);
        Condition.ReceiveMarkupExtension(condition, accepted);
        await Assert.That(wrongMember.Handled).IsFalse();
        await Assert.That(wrongExtension.Handled).IsFalse();
        await Assert.That(accepted.Handled).IsTrue();
        await Assert.That(condition.Binding).IsSameReferenceAs(binding);
    }

    /// <summary>A wrong converter receiver is rejected before its event arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterReceiverChecksTargetBeforeArguments()
    {
        var wrong = await Assert.That(static () => Condition.ReceiveTypeConverter(new(), null!))
            .Throws<ArgumentNullException>();
        var missing = await Assert.That(static () => Condition.ReceiveTypeConverter(null!, null!))
            .Throws<ArgumentNullException>();
        var args = await Assert.That(static () => Condition.ReceiveTypeConverter(new Condition(), null!))
            .Throws<ArgumentNullException>();
        await Assert.That(wrong!.ParamName).IsEqualTo(TargetParameter);
        await Assert.That(missing!.ParamName).IsEqualTo(TargetParameter);
        await Assert.That(args!.ParamName).IsEqualTo("eventArgs");
    }

    /// <summary>Value capture precedes property capture while initialization resolves the property first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterDefersThenResolvesPropertyBeforeValue()
    {
        var condition = new Condition();
        var context = new ConversionContext();
        var value = CreateAssignment(nameof(Condition.Value), "25", context);
        var property = CreateAssignment(nameof(Condition.Property), FrameworkElement.WidthProperty, context);
        var ignored = CreateAssignment(nameof(Condition.SourceName), nameof(Condition), context);
        Condition.ReceiveTypeConverter(condition, value);
        Condition.ReceiveTypeConverter(condition, property);
        Condition.ReceiveTypeConverter(condition, ignored);
        ((ISupportInitialize)condition).BeginInit();
        await Assert.That(value.Handled && property.Handled).IsTrue();
        await Assert.That(ignored.Handled).IsFalse();
        await Assert.That(condition.Property).IsNull();
        await Assert.That(condition.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        ((ISupportInitialize)condition).EndInit();
        await Assert.That(condition.Property).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That((double)condition.Value).IsEqualTo(Dimension);
        await Assert.That(ReadPending(condition, ServiceField)).IsNull();
        await Assert.That(ReadPending(condition, CultureField)).IsNull();
        ((ISupportInitialize)condition).EndInit();
        await Assert.That((double)condition.Value).IsEqualTo(Dimension);
    }

    /// <summary>Failed property resolution clears raw input and retains pending value conversion services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyFailureRetainsPendingValueAndServices()
    {
        var condition = new Condition();
        var context = new ConversionContext();
        Condition.ReceiveTypeConverter(condition, CreateAssignment(nameof(Condition.Property), new(), context));
        Condition.ReceiveTypeConverter(condition, CreateAssignment(nameof(Condition.Value), Dimension, context));
        await Assert.That(() => ((ISupportInitialize)condition).EndInit()).Throws<NotSupportedException>();
        await Assert.That(ReadPending(condition, PropertyField)).IsNull();
        await Assert.That(ReadPending(condition, ValueField)).IsEqualTo((object)Dimension);
        await Assert.That(ReadPending(condition, ServiceField)).IsSameReferenceAs(context);
        await Assert.That(ReadPending(condition, CultureField)).IsSameReferenceAs(CultureInfo.InvariantCulture);
        condition.Property = FrameworkElement.WidthProperty;
        ((ISupportInitialize)condition).EndInit();
        await Assert.That((double)condition.Value).IsEqualTo(Dimension);
        await Assert.That(ReadPending(condition, ServiceField)).IsNull();
    }

    /// <summary>Failed value conversion clears raw input and retains services until successful initialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueFailureRetainsServicesUntilSuccessfulRetry()
    {
        var condition = new Condition { Property = FrameworkElement.WidthProperty };
        var context = new ConversionContext();
        Condition.ReceiveTypeConverter(condition, CreateAssignment(nameof(Condition.Value), "invalid-number", context));
        await Assert.That(() => ((ISupportInitialize)condition).EndInit()).Throws<Exception>();
        await Assert.That(ReadPending(condition, ValueField)).IsNull();
        await Assert.That(ReadPending(condition, ServiceField)).IsSameReferenceAs(context);
        await Assert.That(ReadPending(condition, CultureField)).IsSameReferenceAs(CultureInfo.InvariantCulture);
        ((ISupportInitialize)condition).EndInit();
        await Assert.That(ReadPending(condition, ServiceField)).IsNull();
        await Assert.That(ReadPending(condition, CultureField)).IsNull();
    }

    /// <summary>Creates a deferred converter assignment for one declared condition member.</summary>
    /// <param name="name">The receiving member.</param>
    /// <param name="value">The raw assignment value.</param>
    /// <param name="context">The retained conversion services.</param>
    /// <returns>The assignment arguments.</returns>
    private static XamlSetTypeConverterEventArgs CreateAssignment(string name, object value, ConversionContext context) =>
        new(
            context.SchemaContext.GetXamlType(typeof(Condition)).GetMember(name),
            new TypeConverter(),
            value,
            context,
            CultureInfo.InvariantCulture);

    /// <summary>Creates a markup extension assignment for one declared condition member.</summary>
    /// <param name="name">The receiving member.</param>
    /// <param name="extension">The markup extension.</param>
    /// <param name="context">The assignment services.</param>
    /// <returns>The assignment arguments.</returns>
    private static XamlSetMarkupExtensionEventArgs CreateMarkup(string name, MarkupExtension extension, ConversionContext context) =>
        new(context.SchemaContext.GetXamlType(typeof(Condition)).GetMember(name), extension, context);

    /// <summary>Reads deferred storage to verify failure cleanup and service retention.</summary>
    /// <param name="condition">The initialized condition.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The retained field value.</returns>
    private static object? ReadPending(Condition condition, string name) =>
        typeof(Condition).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(condition);

    /// <summary>Supplies destination-aware schema conversion services.</summary>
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

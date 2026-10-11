// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Xaml;
using DependsOnAttribute = System.Windows.Markup.DependsOnAttribute;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical DataTrigger metadata, XAML content and ordered sealing.</summary>
public sealed class DataTriggerContractTests
{
    /// <summary>A valid setter dimension.</summary>
    private const double Dimension = 25D;

    /// <summary>The canonical sealed data trigger diagnostic.</summary>
    private const string SealedMessage = "After a 'DataTrigger' is in use (sealed), it cannot be modified.";

    /// <summary>Declared properties retain the reference types, metadata and oblivious nullability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaredMetadataAndDefaultsMatchReference()
    {
        var trigger = new DataTrigger();
        var type = typeof(DataTrigger);
        var binding = type.GetProperty(nameof(DataTrigger.Binding), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var value = type.GetProperty(nameof(DataTrigger.Value), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var setters = type.GetProperty(nameof(DataTrigger.Setters), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(TriggerBase));
        await Assert.That(type.GetConstructors().Length).IsEqualTo(1);
        await Assert.That(typeof(IAddChild).IsAssignableFrom(type)).IsTrue();
        await Assert.That(typeof(ISupportInitialize).IsAssignableFrom(type)).IsFalse();
        await Assert.That(type.GetCustomAttribute<ContentPropertyAttribute>()?.Name).IsEqualTo(nameof(DataTrigger.Setters));
        await Assert.That(type.GetCustomAttribute<XamlSetMarkupExtensionAttribute>()?.XamlSetMarkupExtensionHandler)
            .IsEqualTo(nameof(DataTrigger.ReceiveMarkupExtension));
        await Assert.That(type.GetCustomAttribute<XamlSetTypeConverterAttribute>()).IsNull();
        await Assert.That(binding.PropertyType).IsEqualTo(typeof(BindingBase));
        await Assert.That(value.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(setters.PropertyType).IsEqualTo(typeof(SetterBaseCollection));
        await Assert.That(value.GetCustomAttribute<DependsOnAttribute>()?.Name).IsEqualTo(nameof(DataTrigger.Binding));
        await Assert.That(value.GetCustomAttributes(typeof(DependsOnAttribute), true).Length).IsEqualTo(1);
        await Assert.That(setters.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility)
            .IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(setters.CanWrite).IsFalse();
        await Assert.That(trigger.Setters).IsSameReferenceAs(((TriggerBase)trigger).Setters);
        await Assert.That(trigger.Binding).IsNull();
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        var nullability = new NullabilityInfoContext();
        foreach (var property in new[] { binding, value, setters })
        {
            await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(property.GetCustomAttribute<DefaultValueAttribute>()).IsNull();
            await Assert.That(property.GetCustomAttribute<TypeConverterAttribute>()).IsNull();
        }

        foreach (var property in new[] { binding, value })
        {
            var localization = property.GetCustomAttribute<LocalizabilityAttribute>()!;
            await Assert.That(localization.Category).IsEqualTo(LocalizationCategory.None);
            await Assert.That(localization.Readability).IsEqualTo(Readability.Unreadable);
            foreach (var attribute in property.CustomAttributes)
            {
                if (attribute.AttributeType == typeof(LocalizabilityAttribute))
                {
                    await Assert.That(attribute.NamedArguments.Count).IsEqualTo(1);
                    await Assert.That(attribute.NamedArguments[0].MemberName).IsEqualTo(nameof(LocalizabilityAttribute.Readability));
                }
            }

            await Assert.That(nullability.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>All binding declaration kinds are accepted without evaluating or normalizing them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingAcceptsSingleAndAggregateDeclarations()
    {
        var trigger = new DataTrigger();
        foreach (var binding in new BindingBase[] { new Binding(), new MultiBinding() })
        {
            trigger.Binding = binding;
            await Assert.That(trigger.Binding).IsSameReferenceAs(binding);
        }

        trigger.Binding = null!;
        await Assert.That(trigger.Binding).IsNull();
    }

    /// <summary>Markup and expression failures preserve the previous value and canonical diagnostics.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueRejectsMarkupAndExpressionsAndAcceptsLiteralNull()
    {
        var trigger = new DataTrigger();
        var expression = RuntimeHelpers.GetUninitializedObject(typeof(Expression));
        var markup = await Assert.That(() => trigger.Value = new NullExtension()).Throws<ArgumentException>();
        var binding = await Assert.That(() => trigger.Value = new Binding()).Throws<ArgumentException>();
        var invalidExpression = await Assert.That(() => trigger.Value = expression).Throws<ArgumentException>();
        await Assert.That(markup!.Message).IsEqualTo("'NullExtension' is not a valid trigger condition.");
        await Assert.That(binding!.Message).IsEqualTo("'Binding' is not a valid trigger condition.");
        await Assert.That(invalidExpression!.Message).IsEqualTo("Expression type is not a valid trigger condition.");
        await Assert.That(markup.ParamName).IsNull();
        await Assert.That(invalidExpression.ParamName).IsNull();
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
        trigger.Value = null!;
        await Assert.That(trigger.Value).IsNull();
        trigger.Value = DependencyProperty.UnsetValue;
        await Assert.That(trigger.Value).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>The explicit child interface accepts setters and whitespace with ordered argument checks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildInterfaceChecksActualSetterTypeAndText()
    {
        var trigger = new DataTrigger();
        var content = (IAddChild)trigger;
        var setter = new Setter(FrameworkElement.WidthProperty, Dimension);
        content.AddChild(setter);
        content.AddText(null!);
        content.AddText(" \t\r\n");
        var missing = await Assert.That(() => content.AddChild(null!)).Throws<ArgumentNullException>();
        var wrong = await Assert.That(() => content.AddChild(trigger)).Throws<ArgumentException>();
        var text = await Assert.That(() => content.AddText(nameof(DataTrigger))).Throws<ArgumentException>();
        await Assert.That(trigger.Setters[0]).IsSameReferenceAs(setter);
        await Assert.That(trigger.Setters.Count).IsEqualTo(1);
        await Assert.That(missing!.ParamName).IsEqualTo("o");
        await Assert.That(wrong!.ParamName).IsEqualTo("o");
        await Assert.That(text!.Message).IsEqualTo("'DataTrigger' text cannot be added because text is not valid in this element.");
        await Assert.That(text.ParamName).IsNull();
    }

    /// <summary>The markup receiver captures aggregate bindings and forwards every unrelated assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupReceiverCapturesBindingsAndCallsBaseForOtherAssignments()
    {
        var trigger = new DataTrigger();
        var binding = new MultiBinding();
        var accepted = CreateAssignment(nameof(DataTrigger.Binding), binding);
        DataTrigger.ReceiveMarkupExtension(trigger, accepted);
        await Assert.That(accepted.Handled).IsTrue();
        await Assert.That(accepted.BaseCalled).IsFalse();
        await Assert.That(trigger.Binding).IsSameReferenceAs(binding);
        var wrongMember = CreateAssignment(nameof(DataTrigger.Value), binding);
        var wrongExtension = CreateAssignment(nameof(DataTrigger.Binding), new NullExtension());
        var wrongTarget = CreateAssignment(nameof(DataTrigger.Binding), binding);
        DataTrigger.ReceiveMarkupExtension(trigger, wrongMember);
        DataTrigger.ReceiveMarkupExtension(trigger, wrongExtension);
        DataTrigger.ReceiveMarkupExtension(new(), wrongTarget);
        foreach (var assignment in new[] { wrongMember, wrongExtension, wrongTarget })
        {
            await Assert.That(assignment.BaseCalled).IsTrue();
            await Assert.That(assignment.Handled).IsFalse();
        }

        var missingTarget = await Assert.That(static () => DataTrigger.ReceiveMarkupExtension(null!, null!)).Throws<ArgumentNullException>();
        var missingArgs = await Assert.That(static () => DataTrigger.ReceiveMarkupExtension(new(), null!)).Throws<ArgumentNullException>();
        await Assert.That(missingTarget!.ParamName).IsEqualTo("targetObject");
        await Assert.That(missingArgs!.ParamName).IsEqualTo("eventArgs");
    }

    /// <summary>Setter failures precede value freezing and leave the trigger's condition editable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidSetterFailsBeforeConditionValueFreezes()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var trigger = new DataTrigger { Binding = new Binding(), Value = brush };
        trigger.Setters.Add(new Setter());
        var style = CreateStyle(trigger);
        await Assert.That(style.Seal).Throws<ArgumentException>();
        await Assert.That(style.IsSealed).IsFalse();
        await Assert.That(trigger.Setters.IsSealed).IsTrue();
        await Assert.That(brush.IsFrozen).IsFalse();
        trigger.Value = null!;
        trigger.Binding = new MultiBinding();
        await Assert.That(trigger.Value).IsNull();
        await Assert.That(trigger.Binding).IsTypeOf<MultiBinding>();
    }

    /// <summary>Successful sealing freezes the value and locks both condition properties before later invalid proposals.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SealFreezesValueAndMutationGuardsWinBeforeValidation()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var binding = new Binding();
        var trigger = new DataTrigger { Binding = binding, Value = brush };
        var setter = new Setter(FrameworkElement.WidthProperty, Dimension);
        trigger.Setters.Add(setter);
        var style = CreateStyle(trigger);
        style.Seal();
        style.Seal();
        await Assert.That(brush.IsFrozen && setter.IsSealed && trigger.Setters.IsSealed).IsTrue();
        await Assert.That(trigger.Binding).IsSameReferenceAs(binding);
        await Assert.That(trigger.Value).IsSameReferenceAs(brush);
        var valueFailure = await Assert.That(() => trigger.Value = new NullExtension()).Throws<InvalidOperationException>();
        var bindingFailure = await Assert.That(() => trigger.Binding = null!).Throws<InvalidOperationException>();
        await Assert.That(valueFailure!.Message).IsEqualTo(SealedMessage);
        await Assert.That(bindingFailure!.Message).IsEqualTo(SealedMessage);
        var assignment = CreateAssignment(nameof(DataTrigger.Binding), new MultiBinding());
        await Assert.That(() => DataTrigger.ReceiveMarkupExtension(trigger, assignment)).Throws<InvalidOperationException>();
        await Assert.That(assignment.Handled).IsFalse();
        await Assert.That(trigger.Binding).IsSameReferenceAs(binding);
    }

    /// <summary>Value freezing sees sealed setters and can update the condition before its final capture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SealProcessesSettersBeforeFreezingAndCapturingCondition()
    {
        var probe = new CallbackValue();
        var trigger = new DataTrigger { Binding = new Binding(), Value = probe };
        var setter = new Setter(FrameworkElement.WidthProperty, Dimension);
        trigger.Setters.Add(setter);
        var replacement = new Binding();
        var observedSealedSetters = false;
        probe.OnFreeze = () =>
        {
            observedSealedSetters = setter.IsSealed && trigger.Setters.IsSealed;
            trigger.Binding = replacement;
            trigger.Value = null!;
        };
        CreateStyle(trigger).Seal();
        await Assert.That(observedSealedSetters).IsTrue();
        await Assert.That(probe.IsFrozen).IsTrue();
        await Assert.That(trigger.Binding).IsSameReferenceAs(replacement);
        await Assert.That(trigger.Value).IsNull();
        await Assert.That(() => trigger.Value = Dimension).Throws<InvalidOperationException>();
    }

    /// <summary>Creates event arguments that record canonical base-handler forwarding.</summary>
    /// <param name="memberName">The declared property being assigned.</param>
    /// <param name="extension">The proposed markup extension.</param>
    /// <returns>The receiver event arguments.</returns>
    private static RecordingMarkupEventArgs CreateAssignment(string memberName, MarkupExtension extension)
    {
        var context = new XamlSchemaContext();
        var member = context.GetXamlType(typeof(DataTrigger)).GetMember(memberName);
        return new(member, extension);
    }

    /// <summary>Creates a style that seals the supplied trigger.</summary>
    /// <param name="trigger">The trigger definition.</param>
    /// <returns>The containing style.</returns>
    private static Style CreateStyle(DataTrigger trigger)
    {
        var style = new Style(typeof(FrameworkElement));
        style.Triggers.Add(trigger);
        return style;
    }

    /// <summary>Runs a condition callback during the actual freeze phase.</summary>
    private sealed class CallbackValue : Freezable
    {
        /// <summary>Gets or sets the callback executed while the comparison value freezes.</summary>
        internal Action? OnFreeze { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CallbackValue();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                return true;
            }

            OnFreeze?.Invoke();
            return true;
        }
    }

    /// <summary>Observes the virtual CallBase fallback without relying on internal XAML state.</summary>
    /// <param name="member">The property being assigned.</param>
    /// <param name="extension">The markup extension being assigned.</param>
    private sealed class RecordingMarkupEventArgs(XamlMember member, MarkupExtension extension)
        : XamlSetMarkupExtensionEventArgs(member, extension, null!)
    {
        /// <summary>Gets whether the receiver forwarded this assignment.</summary>
        internal bool BaseCalled { get; private set; }

        /// <inheritdoc/>
        public override void CallBase() => BaseCalled = true;
    }
}

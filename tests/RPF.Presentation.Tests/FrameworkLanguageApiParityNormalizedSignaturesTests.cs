// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks normalized framework signatures against native WPF reference metadata.</summary>
public sealed class FrameworkLanguageApiParityNormalizedSignaturesTests
{
    /// <summary>The declared instance members available through the native framework contract.</summary>
    private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>Native dependency-property and routed-event identifiers have oblivious reference metadata.</summary>
    /// <param name="name">The declared field name.</param>
    /// <param name="fieldType">The native field type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkElement.ToolTipProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.DataContextProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.BindingGroupProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.StyleProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.MarginProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.WidthProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.HeightProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.HorizontalAlignmentProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.VerticalAlignmentProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.MinWidthProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.MinHeightProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.MaxWidthProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.MaxHeightProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.NameProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.FlowDirectionProperty), typeof(DependencyProperty))]
    [Arguments(nameof(FrameworkElement.RequestBringIntoViewEvent), typeof(RoutedEvent))]
    public async Task IdentifierFieldsMatchNativeNullability(string name, Type fieldType)
    {
        var field = typeof(FrameworkElement).GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(field.DeclaringType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(field.FieldType).IsEqualTo(fieldType);
        await Assert.That(field.IsPublic && field.IsStatic && field.IsInitOnly).IsTrue();
        await Assert.That(HasNullableAttributes(field.GetCustomAttributesData())).IsFalse();
        var nullability = new NullabilityInfoContext().Create(field);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Reference properties and their accessors retain the native oblivious contract.</summary>
    /// <param name="name">The declared property name.</param>
    /// <param name="propertyType">The native property type.</param>
    /// <param name="writable">Whether the native property exposes a setter.</param>
    /// <param name="publicGetter">Whether the native getter is public.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkElement.ToolTip), typeof(object), true, true)]
    [Arguments(nameof(FrameworkElement.Name), typeof(string), true, true)]
    [Arguments(nameof(FrameworkElement.Style), typeof(Style), true, true)]
    [Arguments(nameof(FrameworkElement.DataContext), typeof(object), true, true)]
    [Arguments(nameof(FrameworkElement.BindingGroup), typeof(BindingGroup), true, true)]
    [Arguments(nameof(FrameworkElement.Parent), typeof(DependencyObject), false, true)]
    [Arguments("LogicalChildren", typeof(IEnumerator), false, false)]
    [Arguments(nameof(FrameworkElement.FocusVisualStyle), typeof(Style), true, true)]
    public async Task ReferencePropertiesMatchNativeNullability(string name, Type propertyType, bool writable, bool publicGetter)
    {
        var property = typeof(FrameworkElement).GetProperty(name, DeclaredInstance)!;
        await Assert.That(property.DeclaringType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.CanWrite).IsEqualTo(writable);
        await Assert.That(property.GetMethod!.IsPublic).IsEqualTo(publicGetter);
        await Assert.That(HasNullableAttributes(property.GetCustomAttributesData())).IsFalse();
        var context = new NullabilityInfoContext();
        var nullability = context.Create(property);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(property.GetMethod.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(HasNullableAttributes(property.GetMethod.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(property.GetMethod.ReturnParameter.GetCustomAttributesData())).IsFalse();
        if (property.SetMethod is not { } setter)
        {
            return;
        }

        await Assert.That(setter.IsPublic).IsTrue();
        await Assert.That(HasNullableAttributes(setter.GetCustomAttributesData())).IsFalse();
        await AssertObliviousParameter(setter.GetParameters()[0], propertyType);
    }

    /// <summary>Binding overloads are selected by their native parameter types rather than by name alone.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BindingAndResourceMethodsMatchNativeNullability()
    {
        await AssertMethod("SetResourceReference", typeof(void), false, typeof(DependencyProperty), typeof(object));
        await AssertMethod("SetBinding", typeof(BindingExpressionBase), false, typeof(DependencyProperty), typeof(BindingBase));
        await AssertMethod("SetBinding", typeof(BindingExpression), false, typeof(DependencyProperty), typeof(string));
        await AssertMethod("GetBindingExpression", typeof(BindingExpression), false, typeof(DependencyProperty));
    }

    /// <summary>Template, logical-child and initialization hooks retain native reference metadata and visibility.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ProtectedMethodsMatchNativeNullability()
    {
        var template = await AssertMethod("GetTemplateChild", typeof(DependencyObject), false, typeof(string));
        await Assert.That(template.IsFamilyOrAssembly).IsTrue();
        foreach (var name in new[] { "AddLogicalChild", "RemoveLogicalChild" })
        {
            var method = await AssertMethod(name, typeof(void), false, typeof(object));
            await Assert.That(method.IsFamilyOrAssembly).IsTrue();
        }

        var initialized = await AssertMethod("OnInitialized", typeof(void), false, typeof(EventArgs));
        await Assert.That(initialized.IsFamily && initialized.IsVirtual && !initialized.IsFinal).IsTrue();
    }

    /// <summary>Focus and flow-direction signatures preserve value types while normalizing reference positions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FocusAndFlowDirectionMethodsRetainValueTypeContracts()
    {
        var move = await AssertMethod("MoveFocus", typeof(bool), false, typeof(TraversalRequest));
        await Assert.That(move.IsPublic && move.IsVirtual && move.IsFinal).IsTrue();
        var predict = await AssertMethod("PredictFocus", typeof(DependencyObject), false, typeof(FocusNavigationDirection));
        await Assert.That(predict.IsPublic && predict.IsVirtual && predict.IsFinal).IsTrue();
        await AssertMethod("GetFlowDirection", typeof(FlowDirection), true, typeof(DependencyObject));
        await AssertMethod("SetFlowDirection", typeof(void), true, typeof(DependencyObject), typeof(FlowDirection));
    }

    /// <summary>The additional framework events retain their native handler types and oblivious accessor parameters.</summary>
    /// <param name="name">The native event name.</param>
    /// <param name="handlerType">The native handler type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkElement.Initialized), typeof(EventHandler))]
    [Arguments(nameof(FrameworkElement.RequestBringIntoView), typeof(RequestBringIntoViewEventHandler))]
    public async Task FrameworkEventsMatchNativeNullability(string name, Type handlerType)
    {
        await AssertEvent(name, handlerType);
    }

    /// <summary>Loaded and Unloaded match raw event and accessor metadata from both native reference assemblies.</summary>
    /// <param name="name">The native event name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkElement.Loaded))]
    [Arguments(nameof(FrameworkElement.Unloaded))]
    public async Task LifecycleEventsMatchNativeRawMetadata(string name)
    {
        var eventInfo = await AssertEvent(name, typeof(RoutedEventHandler));
        await Assert.That(HasNullableAttributes(typeof(FrameworkElement).GetCustomAttributesData())).IsFalse();
        await Assert.That(eventInfo.Attributes).IsEqualTo(EventAttributes.None);
        await Assert.That(eventInfo.GetCustomAttributesData().Count).IsEqualTo(0);
        foreach (var accessor in new[] { eventInfo.AddMethod!, eventInfo.RemoveMethod! })
        {
            await Assert.That(accessor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
            await Assert.That(accessor.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(accessor.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(accessor.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
            var parameters = accessor.GetParameters();
            await Assert.That(parameters.Length).IsEqualTo(1);
            var handler = parameters[0];
            await Assert.That(handler.Name).IsEqualTo("value");
            await Assert.That(handler.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(handler.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(handler.GetRequiredCustomModifiers().Length).IsEqualTo(0);
            await Assert.That(handler.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        }
    }

    /// <summary>Checks a declared native method using its exact overload signature.</summary>
    /// <param name="name">The native method name.</param>
    /// <param name="returnType">The native return type.</param>
    /// <param name="isStatic">Whether the native method is static.</param>
    /// <param name="parameterTypes">The ordered native parameter types.</param>
    /// <returns>The checked method.</returns>
    private static async Task<MethodInfo> AssertMethod(string name, Type returnType, bool isStatic, params Type[] parameterTypes)
    {
        const BindingFlags flags = DeclaredInstance | BindingFlags.Static;
        var method = typeof(FrameworkElement).GetMethod(name, flags, null, parameterTypes, null)!;
        await Assert.That(method.DeclaringType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
        await Assert.That(method.IsStatic).IsEqualTo(isStatic);
        await Assert.That(HasNullableAttributes(method.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(method.ReturnParameter.GetCustomAttributesData())).IsFalse();
        if (returnType != typeof(void))
        {
            var expected = returnType.IsValueType ? NullabilityState.NotNull : NullabilityState.Unknown;
            await Assert.That(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState).IsEqualTo(expected);
        }

        var parameters = method.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(parameterTypes.Length);
        for (var index = 0; index < parameters.Length; index++)
        {
            await AssertObliviousParameter(parameters[index], parameterTypes[index]);
        }

        return method;
    }

    /// <summary>Checks the native event and both handler accessor parameters.</summary>
    /// <param name="name">The native event name.</param>
    /// <param name="handlerType">The native handler type.</param>
    /// <returns>The checked event.</returns>
    private static async Task<EventInfo> AssertEvent(string name, Type handlerType)
    {
        var eventInfo = typeof(FrameworkElement).GetEvent(name, DeclaredInstance)!;
        await Assert.That(eventInfo.DeclaringType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(eventInfo.EventHandlerType).IsEqualTo(handlerType);
        await Assert.That(HasNullableAttributes(eventInfo.GetCustomAttributesData())).IsFalse();
        var nullability = new NullabilityInfoContext().Create(eventInfo);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        foreach (var accessor in new[] { eventInfo.AddMethod!, eventInfo.RemoveMethod! })
        {
            await Assert.That(accessor.IsPublic && !accessor.IsStatic && !accessor.IsVirtual).IsTrue();
            await Assert.That(HasNullableAttributes(accessor.GetCustomAttributesData())).IsFalse();
            await AssertObliviousParameter(accessor.GetParameters()[0], handlerType);
        }

        return eventInfo;
    }

    /// <summary>Checks an oblivious reference parameter or an unchanged nonnullable value parameter.</summary>
    /// <param name="parameter">The reflected parameter.</param>
    /// <param name="parameterType">The native parameter type.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertObliviousParameter(ParameterInfo parameter, Type parameterType)
    {
        await Assert.That(parameter.ParameterType).IsEqualTo(parameterType);
        await Assert.That(HasNullableAttributes(parameter.GetCustomAttributesData())).IsFalse();
        var expected = parameterType.IsValueType ? NullabilityState.NotNull : NullabilityState.Unknown;
        var nullability = new NullabilityInfoContext().Create(parameter);
        await Assert.That(nullability.ReadState).IsEqualTo(expected);
        await Assert.That(nullability.WriteState).IsEqualTo(expected);
    }

    /// <summary>Detects raw compiler nullable annotations or nullable contexts.</summary>
    /// <param name="attributes">The raw custom attributes.</param>
    /// <returns>Whether nullable attributes are present.</returns>
    private static bool HasNullableAttributes(IEnumerable<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
            {
                return true;
            }
        }

        return false;
    }
}

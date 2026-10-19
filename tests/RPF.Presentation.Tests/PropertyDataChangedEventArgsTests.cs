// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF ink property-change carrier and typed delegate.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Bounded reflection inventories are test-only contract assertions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Member counts and delegate arities are pinned metadata values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2228", Justification = "The delegate local verifies the exact public handler type.")]
public sealed class PropertyDataChangedEventArgsTests
{
    /// <summary>Checks storage for every permitted nullable-value combination.</summary>
    /// <param name="nullNewValue">Whether the new value is null.</param>
    /// <param name="nullPreviousValue">Whether the previous value is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task PreservesPermittedConstructorValues(bool nullNewValue, bool nullPreviousValue)
    {
        Guid propertyGuid = Guid.NewGuid();
        object? newValue = nullNewValue ? null : new object();
        object? previousValue = nullPreviousValue ? null : new object();
        var value = new PropertyDataChangedEventArgs(propertyGuid, newValue!, previousValue!);

        await Assert.That(value.PropertyGuid).IsEqualTo(propertyGuid);
        await Assert.That(value.NewValue).IsSameReferenceAs(newValue);
        await Assert.That(value.PreviousValue).IsSameReferenceAs(previousValue);
    }

    /// <summary>Checks the exact localized diagnostic and lack of a parameter name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task RejectsBothNullValuesWithCanonicalLocalizedDiagnostics()
    {
        (string Culture, string Message)[] cases =
        [
            ("en-US", "'newValue' and 'previousValue' cannot both be null."),
            ("cs-CZ", "Hodnoty newValue a previousValue nemohou být obě null."),
            ("de-DE", "\"newValue\" und \"previousValue\" dürfen nicht beide den Wert NULL besitzen."),
            ("es-ES", "\"newValue\" y \"previousValue\" no pueden tener un valor nulo."),
            ("fr-FR", "'newValue' et 'previousValue' ne peuvent pas tous les deux avoir une valeur null."),
            ("it-IT", "'newValue' e 'previousValue' non possono essere entrambi Null."),
            ("ja-JP", "'newValue' および 'previousValue' の両方を NULL にすることはできません。"),
            ("ko-KR", "'newValue'과(와) 'previousValue'은(는) 모두 null일 수 없습니다."),
            ("pl-PL", "Elementy „newValue” i „previousValue” nie mogą mieć jednocześnie wartości null."),
            ("pt-BR", "'newValue' e 'previousValue' não podem ser nulos."),
            ("ru-RU", "\"newValue\" и \"previousValue\" не могут одновременно быть равны NULL."),
            ("tr-TR", "'newValue' ve 'previousValue' aynı anda null olamaz."),
            ("zh-CN", "“newValue”和“previousValue”不可都为 NULL。"),
            ("zh-TW", "'newValue' 與 'previousValue' 不可皆為 null。"),
        ];
        CultureInfo priorCulture = CultureInfo.CurrentCulture;
        CultureInfo priorUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            foreach ((string cultureName, string expectedMessage) in cases)
            {
                CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;

                ArgumentException? exception = null;
                try
                {
                    _ = new PropertyDataChangedEventArgs(Guid.Empty, null!, null!);
                }
                catch (ArgumentException caught)
                {
                    exception = caught;
                }

                await Assert.That(exception).IsNotNull();
                await Assert.That(exception!.Message).IsEqualTo(expectedMessage);
                await Assert.That(exception.ParamName).IsNull();
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = priorCulture;
            CultureInfo.CurrentUICulture = priorUiCulture;
        }
    }

    /// <summary>Checks direct typed dispatch and nullable-oblivious runtime behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelegatePreservesSenderAndPayloadIdentity()
    {
        var sender = new object();
        var payload = new PropertyDataChangedEventArgs(Guid.NewGuid(), new object(), null!);
        object? observedSender = null;
        PropertyDataChangedEventArgs? observedPayload = null;
        PropertyDataChangedEventHandler handler = (actualSender, actualPayload) =>
        {
            observedSender = actualSender;
            observedPayload = actualPayload;
        };

        handler(sender, payload);
        await Assert.That(observedSender).IsSameReferenceAs(sender);
        await Assert.That(observedPayload).IsSameReferenceAs(payload);

        handler(null!, null!);
        await Assert.That(observedSender).IsNull();
        await Assert.That(observedPayload).IsNull();
    }

    /// <summary>Checks canonical class ownership, layout, fields, constructor, properties, and nullability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The single reflection test checks one cohesive metadata contract.")]
    public async Task MatchesGenuineCarrierMetadataAndLayout()
    {
        Type type = typeof(PropertyDataChangedEventArgs);
        await Assert.That((int)type.Attributes).IsEqualTo(0x00100001);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Ink.PropertyDataChangedEventArgs");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.IsAutoLayout).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(EventArgs));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That((type.Attributes & TypeAttributes.BeforeFieldInit) != 0).IsTrue();

        ConstructorInfo constructor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single();
        await Assert.That((int)constructor.Attributes).IsEqualTo(0x00001886);
        ParameterInfo[] parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(3);
        await AssertParameter(parameters[0], "propertyGuid", typeof(Guid), NullabilityState.NotNull);
        await AssertParameter(parameters[1], "newValue", typeof(object), NullabilityState.Unknown);
        await AssertParameter(parameters[2], "previousValue", typeof(object), NullabilityState.Unknown);

        const BindingFlags declaredInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        FieldInfo[] fields = type.GetFields(declaredInstance).OrderBy(static field => field.MetadataToken).ToArray();
        await Assert.That(fields.Length).IsEqualTo(3);
        await AssertField(fields[0], "_propertyGuid", typeof(Guid));
        await AssertField(fields[1], "_newValue", typeof(object));
        await AssertField(fields[2], "_previousValue", typeof(object));

        PropertyInfo[] properties = type.GetProperties(declaredInstance).OrderBy(static property => property.MetadataToken).ToArray();
        await Assert.That(properties.Length).IsEqualTo(3);
        await AssertProperty(properties[0], "PropertyGuid", typeof(Guid), NullabilityState.NotNull);
        await AssertProperty(properties[1], "NewValue", typeof(object), NullabilityState.Unknown);
        await AssertProperty(properties[2], "PreviousValue", typeof(object), NullabilityState.Unknown);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(3);
    }

    /// <summary>Checks canonical delegate ownership, generated members, parameters, and nullability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The single reflection test checks one cohesive metadata contract.")]
    public async Task MatchesGenuineDelegateMetadata()
    {
        Type type = typeof(PropertyDataChangedEventHandler);
        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        await Assert.That((int)type.Attributes).IsEqualTo(0x00000101);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Ink.PropertyDataChangedEventHandler");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(MulticastDelegate));
        await Assert.That((type.Attributes & TypeAttributes.BeforeFieldInit) == 0).IsTrue();

        ConstructorInfo constructor = type.GetConstructors(declaredPublic).Single();
        await Assert.That((int)constructor.Attributes).IsEqualTo(0x00001886);
        ParameterInfo[] constructorParameters = constructor.GetParameters();
        await Assert.That(constructorParameters.Length).IsEqualTo(2);
        await AssertParameter(constructorParameters[0], "object", typeof(object), NullabilityState.Unknown);
        await AssertParameter(constructorParameters[1], "method", typeof(IntPtr), NullabilityState.NotNull);
        await Assert.That(constructor.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(constructor.GetMethodBody()).IsNull();

        MethodInfo[] methods = type.GetMethods(declaredPublic);
        await Assert.That(methods.Length).IsEqualTo(3);
        MethodInfo invoke = methods.Single(static method => method.Name == "Invoke");
        MethodInfo beginInvoke = methods.Single(static method => method.Name == "BeginInvoke");
        MethodInfo endInvoke = methods.Single(static method => method.Name == "EndInvoke");
        await AssertRuntimeDelegateMethod(invoke);
        await AssertRuntimeDelegateMethod(beginInvoke);
        await AssertRuntimeDelegateMethod(endInvoke);

        ParameterInfo[] invokeParameters = invoke.GetParameters();
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(new NullabilityInfoContext().Create(invoke.ReturnParameter).ReadState).IsEqualTo(NullabilityState.NotNull);
        await Assert.That(invokeParameters.Length).IsEqualTo(2);
        await AssertParameter(invokeParameters[0], "sender", typeof(object), NullabilityState.Unknown);
        await AssertParameter(invokeParameters[1], "e", typeof(PropertyDataChangedEventArgs), NullabilityState.Unknown);

        ParameterInfo[] beginParameters = beginInvoke.GetParameters();
        await Assert.That(beginInvoke.ReturnType).IsEqualTo(typeof(IAsyncResult));
        await Assert.That(new NullabilityInfoContext().Create(beginInvoke.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(beginParameters.Length).IsEqualTo(4);
        await AssertParameter(beginParameters[0], "sender", typeof(object), NullabilityState.Unknown);
        await AssertParameter(beginParameters[1], "e", typeof(PropertyDataChangedEventArgs), NullabilityState.Unknown);
        await AssertParameter(beginParameters[2], "callback", typeof(AsyncCallback), NullabilityState.Unknown);
        await AssertParameter(beginParameters[3], "object", typeof(object), NullabilityState.Unknown);

        ParameterInfo[] endParameters = endInvoke.GetParameters();
        await Assert.That(endInvoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(new NullabilityInfoContext().Create(endInvoke.ReturnParameter).ReadState).IsEqualTo(NullabilityState.NotNull);
        await Assert.That(endParameters.Length).IsEqualTo(1);
        await AssertParameter(endParameters[0], "result", typeof(IAsyncResult), NullabilityState.Unknown);
    }

    /// <summary>Checks one parameter's name, type, and nullability.</summary>
    /// <param name="parameter">The reflected parameter.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="parameterType">The expected parameter type.</param>
    /// <param name="nullability">The expected read nullability.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertParameter(ParameterInfo parameter, string name, Type parameterType, NullabilityState nullability)
    {
        await Assert.That(parameter.Name).IsEqualTo(name);
        await Assert.That(parameter.ParameterType).IsEqualTo(parameterType);
        await Assert.That((int)parameter.Attributes).IsEqualTo(0);
        await Assert.That(new NullabilityInfoContext().Create(parameter).ReadState).IsEqualTo(nullability);
    }

    /// <summary>Checks one canonical mutable private field.</summary>
    /// <param name="field">The reflected field.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="fieldType">The expected field type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertField(FieldInfo field, string name, Type fieldType)
    {
        await Assert.That(field.Name).IsEqualTo(name);
        await Assert.That(field.FieldType).IsEqualTo(fieldType);
        await Assert.That((int)field.Attributes).IsEqualTo(1);
        await Assert.That(field.IsPrivate).IsTrue();
        await Assert.That(field.IsInitOnly).IsFalse();
        await Assert.That(field.IsStatic).IsFalse();
    }

    /// <summary>Checks one canonical getter-only property.</summary>
    /// <param name="property">The reflected property.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="propertyType">The expected property type.</param>
    /// <param name="nullability">The expected read nullability.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertProperty(PropertyInfo property, string name, Type propertyType, NullabilityState nullability)
    {
        await Assert.That(property.Name).IsEqualTo(name);
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That((int)property.Attributes).IsEqualTo(0);
        await Assert.That((int)property.GetMethod!.Attributes).IsEqualTo(0x00000886);
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.GetMethod.IsVirtual).IsFalse();
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(nullability);
    }

    /// <summary>Checks one runtime-implemented delegate method.</summary>
    /// <param name="method">The reflected delegate method.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRuntimeDelegateMethod(MethodInfo method)
    {
        await Assert.That((int)method.Attributes).IsEqualTo(0x000001C6);
        await Assert.That(method.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(method.IsVirtual).IsTrue();
        await Assert.That(method.IsFinal).IsFalse();
        await Assert.That(method.GetMethodBody()).IsNull();
    }
}

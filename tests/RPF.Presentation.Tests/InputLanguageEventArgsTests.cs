// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive input-language payload family.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Member counts and delegate arities are pinned metadata contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories are clearer as exact queries and are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2228", Justification = "The delegate local exposes exact typed invocation and reference identity.")]
public sealed class InputLanguageEventArgsTests
{
    /// <summary>Checks that both concrete payloads preserve culture identity, including null.</summary>
    /// <param name="nullNewLanguage">Whether the new language is null.</param>
    /// <param name="nullPreviousLanguage">Whether the previous language is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PreservesCultureReferences(bool nullNewLanguage, bool nullPreviousLanguage)
    {
        CultureInfo? newLanguage = nullNewLanguage ? null : new CultureInfo("fr-FR");
        CultureInfo? previousLanguage = nullPreviousLanguage ? null : new CultureInfo("en-US");
        InputLanguageEventArgs changed = new InputLanguageChangedEventArgs(newLanguage!, previousLanguage!);
        InputLanguageEventArgs changing = new InputLanguageChangingEventArgs(newLanguage!, previousLanguage!);

        await Assert.That(changed.NewLanguage).IsSameReferenceAs(newLanguage);
        await Assert.That(changed.PreviousLanguage).IsSameReferenceAs(previousLanguage);
        await Assert.That(changing.NewLanguage).IsSameReferenceAs(newLanguage);
        await Assert.That(changing.PreviousLanguage).IsSameReferenceAs(previousLanguage);
    }

    /// <summary>Checks the mutable rejection flag and its false default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectedRoundTrips()
    {
        var value = new InputLanguageChangingEventArgs(CultureInfo.InvariantCulture, CultureInfo.CurrentCulture);
        await Assert.That(value.Rejected).IsFalse();
        value.Rejected = true;
        await Assert.That(value.Rejected).IsTrue();
        value.Rejected = false;
        await Assert.That(value.Rejected).IsFalse();
    }

    /// <summary>Checks that the base payload's two public accessors remain overridable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VirtualCultureAccessorsCanBeOverridden()
    {
        var newLanguage = new CultureInfo("fr-FR");
        var previousLanguage = new CultureInfo("en-US");
        InputLanguageEventArgs value = new OverridingInputLanguageEventArgs(newLanguage, previousLanguage);

        await Assert.That(value.NewLanguage).IsSameReferenceAs(previousLanguage);
        await Assert.That(value.PreviousLanguage).IsSameReferenceAs(newLanguage);
    }

    /// <summary>Checks direct typed delegate invocation and sender/payload identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelegatePreservesIdentity()
    {
        var sender = new object();
        InputLanguageEventArgs payload = new InputLanguageChangedEventArgs(CultureInfo.InvariantCulture, CultureInfo.CurrentCulture);
        object? observedSender = null;
        InputLanguageEventArgs? observedPayload = null;
        InputLanguageEventHandler handler = (actualSender, actualPayload) =>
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

    /// <summary>Checks canonical ownership, inheritance, constructors, properties and oblivious references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesGenuinePayloadMetadata()
    {
        var baseType = typeof(InputLanguageEventArgs);
        var changedType = typeof(InputLanguageChangedEventArgs);
        var changingType = typeof(InputLanguageChangingEventArgs);

        foreach (var type in new[] { baseType, changedType, changingType })
        {
            await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
            await Assert.That(type.IsPublic).IsTrue();
            await Assert.That(type.IsSealed).IsFalse();
        }

        await Assert.That(baseType.IsAbstract).IsTrue();
        await Assert.That(baseType.BaseType).IsEqualTo(typeof(EventArgs));
        await Assert.That((baseType.Attributes & TypeAttributes.BeforeFieldInit) != 0).IsTrue();
        await Assert.That(changedType.IsAbstract).IsFalse();
        await Assert.That(changingType.IsAbstract).IsFalse();
        await Assert.That(changedType.BaseType).IsEqualTo(baseType);
        await Assert.That(changingType.BaseType).IsEqualTo(baseType);
        await Assert.That((changedType.Attributes & TypeAttributes.BeforeFieldInit) != 0).IsTrue();
        await Assert.That((changingType.Attributes & TypeAttributes.BeforeFieldInit) != 0).IsTrue();

        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        const BindingFlags declaredNonPublic = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var baseConstructor = baseType.GetConstructors(declaredNonPublic).Single();
        await Assert.That(baseConstructor.IsFamily).IsTrue();
        await Assert.That(baseConstructor.IsAssembly).IsFalse();
        await Assert.That(baseConstructor.IsFamilyOrAssembly).IsFalse();
        await AssertCultureParameters(baseConstructor.GetParameters());

        var baseFields = baseType.GetFields(declaredNonPublic);
        await Assert.That(baseFields.Length).IsEqualTo(2);
        await AssertMutablePrivateField(baseType.GetField("_newLanguageId", declaredNonPublic)!, typeof(CultureInfo));
        await AssertMutablePrivateField(baseType.GetField("_previousLanguageId", declaredNonPublic)!, typeof(CultureInfo));

        var newLanguage = baseType.GetProperty(nameof(InputLanguageEventArgs.NewLanguage), declaredPublic)!;
        var previousLanguage = baseType.GetProperty(nameof(InputLanguageEventArgs.PreviousLanguage), declaredPublic)!;
        await AssertCultureGetter(newLanguage, baseType);
        await AssertCultureGetter(previousLanguage, baseType);
        await Assert.That(baseType.GetProperties(declaredPublic).Length).IsEqualTo(2);

        await AssertConcreteConstructor(changedType);
        await AssertConcreteConstructor(changingType);
        await Assert.That(changedType.GetProperties(declaredPublic).Length).IsEqualTo(0);

        var rejected = changingType.GetProperty(nameof(InputLanguageChangingEventArgs.Rejected), declaredPublic)!;
        await Assert.That(changingType.GetProperties(declaredPublic).Length).IsEqualTo(1);
        await Assert.That(rejected.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(rejected.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(rejected.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(rejected.GetMethod.DeclaringType).IsEqualTo(changingType);
        await Assert.That(rejected.SetMethod.DeclaringType).IsEqualTo(changingType);
        var changingFields = changingType.GetFields(declaredNonPublic);
        await Assert.That(changingFields.Length).IsEqualTo(1);
        await AssertMutablePrivateField(changingType.GetField("_rejected", declaredNonPublic)!, typeof(bool));
    }

    /// <summary>Checks the canonical sealed delegate metadata and runtime-implemented method bodies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesGenuineDelegateMetadata()
    {
        var delegateType = typeof(InputLanguageEventHandler);
        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        await Assert.That(delegateType.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(delegateType.IsPublic).IsTrue();
        await Assert.That(delegateType.IsSealed).IsTrue();
        await Assert.That(delegateType.IsAbstract).IsFalse();
        await Assert.That(delegateType.BaseType).IsEqualTo(typeof(MulticastDelegate));
        await Assert.That((delegateType.Attributes & TypeAttributes.BeforeFieldInit) == 0).IsTrue();

        var constructor = delegateType.GetConstructors(declaredPublic).Single();
        var constructorParameters = constructor.GetParameters();
        await Assert.That(constructorParameters.Length).IsEqualTo(2);
        await Assert.That(constructorParameters[0].Name).IsEqualTo("object");
        await Assert.That(constructorParameters[0].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(constructorParameters[1].Name).IsEqualTo("method");
        await Assert.That(constructorParameters[1].ParameterType).IsEqualTo(typeof(IntPtr));
        await Assert.That(constructor.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(constructor.GetMethodBody()).IsNull();

        var invoke = delegateType.GetMethod("Invoke", declaredPublic)!;
        var beginInvoke = delegateType.GetMethod("BeginInvoke", declaredPublic)!;
        var endInvoke = delegateType.GetMethod("EndInvoke", declaredPublic)!;
        await Assert.That(delegateType.GetMethods(declaredPublic).Length).IsEqualTo(3);
        await AssertRuntimeDelegateMethod(invoke);
        await AssertRuntimeDelegateMethod(beginInvoke);
        await AssertRuntimeDelegateMethod(endInvoke);

        var invokeParameters = invoke.GetParameters();
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(invokeParameters.Length).IsEqualTo(2);
        await Assert.That(invokeParameters[0].Name).IsEqualTo("sender");
        await Assert.That(invokeParameters[0].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(invokeParameters[1].Name).IsEqualTo("e");
        await Assert.That(invokeParameters[1].ParameterType).IsEqualTo(typeof(InputLanguageEventArgs));
        await Assert.That(new NullabilityInfoContext().Create(invokeParameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(new NullabilityInfoContext().Create(invokeParameters[1]).ReadState).IsEqualTo(NullabilityState.Unknown);

        var beginParameters = beginInvoke.GetParameters();
        await Assert.That(beginInvoke.ReturnType).IsEqualTo(typeof(IAsyncResult));
        await Assert.That(beginParameters.Length).IsEqualTo(4);
        await Assert.That(beginParameters[0].Name).IsEqualTo("sender");
        await Assert.That(beginParameters[0].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(beginParameters[1].Name).IsEqualTo("e");
        await Assert.That(beginParameters[1].ParameterType).IsEqualTo(typeof(InputLanguageEventArgs));
        await Assert.That(beginParameters[2].Name).IsEqualTo("callback");
        await Assert.That(beginParameters[2].ParameterType).IsEqualTo(typeof(AsyncCallback));
        await Assert.That(beginParameters[3].Name).IsEqualTo("object");
        await Assert.That(beginParameters[3].ParameterType).IsEqualTo(typeof(object));

        var endParameters = endInvoke.GetParameters();
        await Assert.That(endInvoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(endParameters.Length).IsEqualTo(1);
        await Assert.That(endParameters[0].Name).IsEqualTo("result");
        await Assert.That(endParameters[0].ParameterType).IsEqualTo(typeof(IAsyncResult));
    }

    /// <summary>Checks the two canonical culture parameters and their nullable-oblivious metadata.</summary>
    /// <param name="parameters">The constructor parameters.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertCultureParameters(ParameterInfo[] parameters)
    {
        await Assert.That(parameters.Length).IsEqualTo(2);
        await Assert.That(parameters[0].Name).IsEqualTo("newLanguageId");
        await Assert.That(parameters[1].Name).IsEqualTo("previousLanguageId");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(CultureInfo));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(CultureInfo));
        await Assert.That(new NullabilityInfoContext().Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(new NullabilityInfoContext().Create(parameters[1]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks a concrete payload's sole public constructor.</summary>
    /// <param name="type">The payload type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertConcreteConstructor(Type type)
    {
        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var constructor = type.GetConstructors(declaredPublic).Single();
        await AssertCultureParameters(constructor.GetParameters());
    }

    /// <summary>Checks one culture getter's exact virtual shape.</summary>
    /// <param name="property">The property.</param>
    /// <param name="declaringType">The expected declaring type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertCultureGetter(PropertyInfo property, Type declaringType)
    {
        var getter = property.GetMethod!;
        await Assert.That(property.PropertyType).IsEqualTo(typeof(CultureInfo));
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(getter.IsVirtual).IsTrue();
        await Assert.That(getter.IsFinal).IsFalse();
        await Assert.That(getter.IsAbstract).IsFalse();
        await Assert.That(getter.DeclaringType).IsEqualTo(declaringType);
        await Assert.That(getter.GetBaseDefinition()).IsEqualTo(getter);
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks one genuine private backing field's type and non-init-only shape.</summary>
    /// <param name="field">The field.</param>
    /// <param name="fieldType">The expected field type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertMutablePrivateField(FieldInfo field, Type fieldType)
    {
        await Assert.That(field.IsPrivate).IsTrue();
        await Assert.That(field.IsStatic).IsFalse();
        await Assert.That(field.IsInitOnly).IsFalse();
        await Assert.That(field.FieldType).IsEqualTo(fieldType);
    }

    /// <summary>Checks one compiler-emitted delegate method's body and method flags.</summary>
    /// <param name="method">The delegate method.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRuntimeDelegateMethod(MethodInfo method)
    {
        await Assert.That(method.IsPublic).IsTrue();
        await Assert.That(method.IsVirtual).IsTrue();
        await Assert.That(method.IsFinal).IsFalse();
        await Assert.That(method.IsAbstract).IsFalse();
        await Assert.That(method.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(method.GetMethodBody()).IsNull();
    }

    /// <summary>Exposes the protected base constructor and proves both culture getters are virtual.</summary>
    private sealed class OverridingInputLanguageEventArgs : InputLanguageEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="OverridingInputLanguageEventArgs"/> class.</summary>
        /// <param name="newLanguageId">The new input language.</param>
        /// <param name="previousLanguageId">The previous input language.</param>
        public OverridingInputLanguageEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId)
            : base(newLanguageId, previousLanguageId)
        {
        }

        /// <inheritdoc/>
        public override CultureInfo NewLanguage => base.PreviousLanguage;

        /// <inheritdoc/>
        public override CultureInfo PreviousLanguage => base.NewLanguage;
    }
}

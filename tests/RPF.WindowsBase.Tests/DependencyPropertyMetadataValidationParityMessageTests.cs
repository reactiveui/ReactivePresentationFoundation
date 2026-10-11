// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the exact WPF exception shapes and diagnostics for metadata registration and override validation.</summary>
public sealed class DependencyPropertyMetadataValidationParityMessageTests
{
    /// <summary>The initial registered default.</summary>
    private const int InitialDefault = 11;

    /// <summary>The first override default.</summary>
    private const int OverrideDefault = 2;

    /// <summary>The replacement default used by rejected overrides and validators.</summary>
    private const int ReplacementDefault = 3;

    /// <summary>The metadata-set diagnostic shared by sealed metadata assignments.</summary>
    private const string SealedMetadataMessage = "Cannot change property metadata after it has been associated with a property.";

    /// <summary>The diagnostic shared by sealed metadata reused for another registration or override.</summary>
    private const string AlreadyAssociatedMessage = "Metadata is already associated with a type and property. A new one must be created.";

    /// <summary>A registered default whose type does not match the property type reports WPF's type diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationDefaultTypeMismatchUsesWpfDiagnostic()
    {
        const string name = nameof(RegistrationDefaultTypeMismatchUsesWpfDiagnostic);
        var error = Capture(static () => DependencyProperty.Register(name, typeof(int), typeof(Owner), new("wrong")));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)error!).ParamName).IsNull();
        await Assert.That(error!.Message).IsEqualTo($"Default value type does not match type of property '{name}'.");
    }

    /// <summary>An expression is rejected as a metadata default before user validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationExpressionDefaultUsesWpfDiagnostic()
    {
        const string name = nameof(RegistrationExpressionDefaultUsesWpfDiagnostic);
        var error = Capture(static () => DependencyProperty.Register(name, typeof(object), typeof(Owner), new(new Expression())));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo("An Expression object is not a valid default value for a DependencyProperty.");
    }

    /// <summary>A dispatcher-bound default that cannot be sealed reports WPF's thread-affinity diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationThreadBoundDefaultUsesWpfDiagnostic()
    {
        const string name = nameof(RegistrationThreadBoundDefaultUsesWpfDiagnostic);
        var error = Capture(static () => DependencyProperty.Register(name, typeof(object), typeof(Owner), new(new DependencyObject())));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo($"Default value for the '{name}' property cannot be bound to a specific thread.");
    }

    /// <summary>A supplied default rejected by the validator reports WPF's validation diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationValidatorFailureUsesWpfDiagnostic()
    {
        const string name = nameof(RegistrationValidatorFailureUsesWpfDiagnostic);
        var error = Capture(static () => DependencyProperty.Register(name, typeof(int), typeof(Owner), new(ReplacementDefault), static _ => false));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo($"Default value for '{name}' property is not valid because ValidateValueCallback failed.");
    }

    /// <summary>Each registration form reports the automatic-default diagnostic with the property and owner names.</summary>
    /// <param name="kind">The registration form to exercise.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Register")]
    [Arguments("RegisterReadOnly")]
    [Arguments("RegisterAttached")]
    [Arguments("RegisterAttachedReadOnly")]
    public async Task AutomaticDefaultFailureUsesWpfDiagnostic(string kind)
    {
        var name = $"{nameof(AutomaticDefaultFailureUsesWpfDiagnostic)}_{kind}";
        ValidateValueCallback reject = static _ => false;
        var error = Capture(() => _ = kind switch
        {
            "Register" => DependencyProperty.Register(name, typeof(int), typeof(Owner), null, reject),
            "RegisterReadOnly" => DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(Owner), null, reject).DependencyProperty,
            "RegisterAttached" => DependencyProperty.RegisterAttached(name, typeof(int), typeof(Owner), null, reject),
            _ => DependencyProperty.RegisterAttachedReadOnly(name, typeof(int), typeof(Owner), null, reject).DependencyProperty,
        });

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo(AutoGenerateMessage(name));
    }

    /// <summary>Sealed metadata is an argument error for ordinary and read-only registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedMetadataRejectsOrdinaryRegistrationsAsArgumentErrors()
    {
        var sealedMetadata = SealedSource();
        var ordinary = Capture(() => DependencyProperty.Register($"{nameof(SealedMetadataRejectsOrdinaryRegistrationsAsArgumentErrors)}Ordinary", typeof(int), typeof(Owner), sealedMetadata));
        var readOnly = Capture(() => DependencyProperty.RegisterReadOnly($"{nameof(SealedMetadataRejectsOrdinaryRegistrationsAsArgumentErrors)}ReadOnly", typeof(int), typeof(Owner), sealedMetadata));

        await Assert.That(ordinary).IsTypeOf<ArgumentException>();
        await Assert.That(ordinary!.Message).IsEqualTo(AlreadyAssociatedMessage);
        await Assert.That(readOnly).IsTypeOf<ArgumentException>();
        await Assert.That(readOnly!.Message).IsEqualTo(AlreadyAssociatedMessage);
    }

    /// <summary>Attached registration accepts sealed defaults and publishes the same metadata instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedRegistrationAcceptsSealedDefaultMetadata()
    {
        var sealedMetadata = SealedSource();
        var property = DependencyProperty.RegisterAttached(nameof(AttachedRegistrationAcceptsSealedDefaultMetadata), typeof(int), typeof(Owner), sealedMetadata);

        await Assert.That(property.DefaultMetadata).IsSameReferenceAs(sealedMetadata);
    }

    /// <summary>Sealed metadata cannot change its default or callbacks and reports WPF's metadata diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedMetadataSettersUseWpfDiagnostic()
    {
        var metadata = new PropertyMetadata(InitialDefault);
        _ = DependencyProperty.RegisterAttached(nameof(SealedMetadataSettersUseWpfDiagnostic), typeof(int), typeof(Owner), metadata);
        var defaultError = Capture(() => metadata.DefaultValue = 1);
        var callbackError = Capture(() => metadata.PropertyChangedCallback = null);

        await Assert.That(defaultError).IsTypeOf<InvalidOperationException>();
        await Assert.That(defaultError!.Message).IsEqualTo(SealedMetadataMessage);
        await Assert.That(callbackError).IsTypeOf<InvalidOperationException>();
        await Assert.That(callbackError!.Message).IsEqualTo(SealedMetadataMessage);
    }

    /// <summary>Unset is not a metadata default and reports WPF's argument diagnostic without a parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsetMetadataDefaultUsesWpfDiagnostic()
    {
        var error = Capture(static () => _ = new PropertyMetadata(DependencyProperty.UnsetValue));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)error!).ParamName).IsNull();
        await Assert.That(error!.Message).IsEqualTo("Default value cannot be 'Unset'.");
    }

    /// <summary>A second metadata override for the same type reports WPF's duplicate diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateOverrideUsesWpfDiagnostic()
    {
        _ = new Child();
        const string name = nameof(DuplicateOverrideUsesWpfDiagnostic);
        var property = DependencyProperty.RegisterAttached(name, typeof(int), typeof(Owner), new(InitialDefault));
        property.OverrideMetadata(typeof(Child), new(OverrideDefault));
        var error = Capture(() => property.OverrideMetadata(typeof(Child), new(ReplacementDefault)));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo("PropertyMetadata is already registered for type 'Child'.");
    }

    /// <summary>A read-only property rejects metadata overrides without a key with WPF's authorization diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyOverrideWithoutKeyUsesWpfDiagnostic()
    {
        const string name = nameof(ReadOnlyOverrideWithoutKeyUsesWpfDiagnostic);
        var key = DependencyProperty.RegisterAttachedReadOnly(name, typeof(int), typeof(Owner), new(InitialDefault));
        var error = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(Child), new(ReplacementDefault)));

        await Assert.That(error).IsTypeOf<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo($"'{name}' property was registered as read-only and its metadata cannot be overridden without an authorization key.");
    }

    /// <summary>Creates a sealed attached default that other registrations can reuse as sealed metadata.</summary>
    /// <returns>The sealed default metadata.</returns>
    private static PropertyMetadata SealedSource() =>
        DependencyProperty.RegisterAttached(nameof(SealedSource) + Guid.NewGuid().ToString("N"), typeof(int), typeof(Owner), new(InitialDefault)).DefaultMetadata;

    /// <summary>Builds the automatic-default diagnostic for the owner used by these tests.</summary>
    /// <param name="name">The property name.</param>
    /// <returns>The exact WPF diagnostic.</returns>
    private static string AutoGenerateMessage(string name) =>
        $"Cannot automatically generate a valid default value for property '{name}'. Specify a default value explicitly when owner type 'Owner' is registering this DependencyProperty.";

    /// <summary>Captures a synchronous metadata operation failure.</summary>
    /// <param name="action">The operation to attempt.</param>
    /// <returns>The failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Serves as the registration owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>Serves as a valid metadata override target.</summary>
    private sealed class Child : Owner;
}

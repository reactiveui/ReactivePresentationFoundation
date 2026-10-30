// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks delayed initialization registration against WPF writer lines 2189-2204 and 2556-2559.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Deferred registration wraps a noncritical scope error at the saved target context location.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationFixupRegistrationWrapsScopeErrorAtSavedTargetContextLocation()
    {
        const int registrationLine = 91;
        const int registrationPosition = 17;
        const int expectedConversionCalls = 2;
        var failure = new InvalidOperationException("external registration rejected");
        var names = new InitializationRegistrationScope(failure);
        var state = new InitializationFixupState();
        var root = new InitializationFixupRoot();
        using var writer = CreateInitializationRegistrationWriter(root, names);
        names.OnRegister = () => writer.SetLineInfo(registrationLine, registrationPosition);
        try
        {
            StartInitializationRegistration(writer, state);
            var error = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(error!.InnerException).IsSameReferenceAs(failure);
            await Assert.That(error.Message).Contains("Could not register named object. external registration rejected");
            await Assert.That(error.LineNumber).IsEqualTo(0);
            await Assert.That(error.LinePosition).IsEqualTo(0);
            await Assert.That(names.RegisteredName).IsEqualTo(ConvertedName);
            await Assert.That(names.RegisteredValue).IsSameReferenceAs(state.Result);
            await Assert.That(state.Calls).IsEqualTo(expectedConversionCalls);
            await Assert.That(root.Value).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Native CriticalExceptions.IsCriticalException keeps security errors unwrapped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationFixupRegistrationPreservesCriticalScopeError()
    {
        var failure = new System.Security.SecurityException("critical external registration");
        var names = new InitializationRegistrationScope(failure);
        var state = new InitializationFixupState();
        using var writer = CreateInitializationRegistrationWriter(new(), names);
        try
        {
            StartInitializationRegistration(writer, state);
            var error = await Assert.That(() => writer.WriteEndObject()).Throws<System.Security.SecurityException>();
            await Assert.That(error).IsSameReferenceAs(failure);
            await Assert.That(names.RegisteredValue).IsSameReferenceAs(state.Result);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer that directly registers into the external scope.</summary>
    /// <param name="root">The supplied root object.</param>
    /// <param name="names">The scope that rejects registration.</param>
    /// <returns>The configured writer.</returns>
    private static XamlObjectWriter CreateInitializationRegistrationWriter(InitializationFixupRoot root, InitializationRegistrationScope names)
        => new(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
            RegisterNamesOnExternalNamescope = true,
        });

    /// <summary>Queues a converted value with distinct saved and completion locations.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="state">The converter observations.</param>
    private static void StartInitializationRegistration(XamlObjectWriter writer, InitializationFixupState state)
    {
        const int targetLine = 31;
        const int targetPosition = 7;
        const int completionLine = 63;
        const int completionPosition = 11;
        var type = writer.SchemaContext.GetXamlType(typeof(InitializationFixupRoot));
        writer.WriteStartObject(type);
        writer.SetLineInfo(targetLine, targetPosition);
        WriteInitializationFixupValue(writer, type, state);
        writer.SetLineInfo(completionLine, completionPosition);
    }

    /// <summary>Captures the registration attempt before throwing the supplied exception.</summary>
    /// <param name="failure">The registration failure.</param>
    private sealed class InitializationRegistrationScope(Exception failure) : INameScope
    {
        /// <summary>Gets or sets the registration callback.</summary>
        public Action? OnRegister { get; set; }

        /// <summary>Gets the attempted registration name.</summary>
        public string? RegisteredName { get; private set; }

        /// <summary>Gets the attempted registration value.</summary>
        public object? RegisteredValue { get; private set; }

        /// <inheritdoc/>
        public object FindName(string name) => null!;

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement)
        {
            RegisteredName = name;
            RegisteredValue = scopedElement;
            OnRegister?.Invoke();
            throw failure;
        }

        /// <inheritdoc/>
        public void UnregisterName(string name)
        {
        }
    }
}

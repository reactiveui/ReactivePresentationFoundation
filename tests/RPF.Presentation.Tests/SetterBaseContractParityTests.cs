// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF SetterBase metadata and sealing behavior.</summary>
public sealed class SetterBaseContractParityTests
{
    /// <summary>A valid initial setter value.</summary>
    private const double InitialValue = 20;

    /// <summary>A distinct valid setter value.</summary>
    private const double ReplacementValue = 30;

    /// <summary>The WPF sealed setter diagnostic.</summary>
    private const string SealedMessage = "After a 'SetterBase' is in use (sealed), it cannot be modified.";

    /// <summary>WPF exposes getter-only sealed state and marks the base type as ignored by localization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedPropertyAndLocalizationMatchWpf()
    {
        var type = typeof(SetterBase);
        var property = type.GetProperty(
            nameof(SetterBase.IsSealed),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var constructor = type.GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            Type.EmptyTypes,
            modifiers: null);
        var localizability = type.GetCustomAttribute<LocalizabilityAttribute>(inherit: false);
        var getter = property!.GetMethod!;

        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(property).IsNotNull();
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(getter.IsPublic).IsTrue();
        await Assert.That(getter.IsVirtual).IsFalse();
        await Assert.That(property.GetSetMethod(nonPublic: true)).IsNull();
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsAssembly).IsTrue();
        await Assert.That(localizability).IsNotNull();
        await Assert.That(localizability!.Category).IsEqualTo(LocalizationCategory.Ignore);
    }

    /// <summary>A valid style seal makes every concrete setter property reject valid edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedSetterRejectsValidEditsWithoutChangingState()
    {
        var setter = new Setter(FrameworkElement.WidthProperty, InitialValue);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        var before = setter.IsSealed;
        style.Seal();
        var after = setter.IsSealed;
        var propertyFailure = CaptureFailure(() => setter.Property = FrameworkElement.HeightProperty);
        var sameValueFailure = CaptureFailure(() => setter.Value = InitialValue);
        var valueFailure = CaptureFailure(() => setter.Value = ReplacementValue);
        var targetFailure = CaptureFailure(() => setter.TargetName = "target");
        var property = setter.Property;
        var value = (double)setter.Value!;
        var target = setter.TargetName;

        await Assert.That(before).IsFalse();
        await Assert.That(after).IsTrue();
        foreach (var failure in new[] { propertyFailure, sameValueFailure, valueFailure, targetFailure })
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo(SealedMessage);
        }

        await Assert.That(property).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That(value).IsEqualTo(InitialValue);
        await Assert.That(target).IsNull();
    }

    /// <summary>A failed validation leaves the setter mutable and a later valid seal succeeds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedSealLeavesSetterMutableUntilSuccessfulRetry()
    {
        var setter = new Setter();
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        var failure = CaptureFailure(style.Seal);
        var failedState = setter.IsSealed;
        setter.Property = FrameworkElement.WidthProperty;
        setter.Value = InitialValue;
        style.Seal();
        var sealedState = setter.IsSealed;
        var laterFailure = CaptureFailure(() => setter.Value = ReplacementValue);

        await Assert.That(failure).IsTypeOf<ArgumentException>();
        await Assert.That(failedState).IsFalse();
        await Assert.That(sealedState).IsTrue();
        await Assert.That(laterFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(laterFailure!.Message).IsEqualTo(SealedMessage);
    }

    /// <summary>The sealed-state getter can be read sequentially from a foreign thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedStateCanBeReadFromAnotherThread()
    {
        var setter = new Setter(FrameworkElement.WidthProperty, InitialValue);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        var before = ReadOnWorker(setter);
        style.Seal();
        var after = ReadOnWorker(setter);

        await Assert.That(before.Failure).IsNull();
        await Assert.That(before.Value).IsFalse();
        await Assert.That(after.Failure).IsNull();
        await Assert.That(after.Value).IsTrue();
    }

    /// <summary>Captures a synchronous failure on the owning thread.</summary>
    /// <param name="action">The operation under test.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Reads the setter state on a joined worker thread.</summary>
    /// <param name="setter">The setter to inspect.</param>
    /// <returns>The observed state and any failure.</returns>
    private static (bool Value, Exception? Failure) ReadOnWorker(SetterBase setter)
    {
        var value = false;
        Exception? failure = null;
        var worker = new Thread(() => failure = CaptureFailure(() => value = setter.IsSealed));
        worker.Start();
        worker.Join();
        return (value, failure);
    }
}

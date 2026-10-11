// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the legacy UI element persistence identifier contract.</summary>
public sealed class PersistIdTests
{
    /// <summary>The reflected property name used to avoid compile-time references to the obsolete API.</summary>
    private const string PersistIdPropertyName = "PersistId";

    /// <summary>The reflected setter method name.</summary>
    private const string PersistIdSetterMethodName = "SetPersistId";

    /// <summary>The default value of a persistence identifier.</summary>
    private const int DefaultPersistId = 0;

    /// <summary>The negative persistence identifier used to check that values are not validated.</summary>
    private const int NegativePersistId = -1;

    /// <summary>The maximum persistence identifier used to check that values are not validated.</summary>
    private const int MaximumPersistId = int.MaxValue;

    /// <summary>Checks the public getter shape and its serialization and obsolescence metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicPropertyHasCanonicalReadOnlyMetadata()
    {
        var property = typeof(UIElement).GetProperty(PersistIdPropertyName, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException("The public PersistId property was not found.");
        var getter = property.GetMethod;
        var serialization = property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>();
        var obsolete = property.GetCustomAttribute<ObsoleteAttribute>();

        await Assert.That(property.PropertyType).IsEqualTo(typeof(int));
        await Assert.That(getter is { IsPublic: true, IsSpecialName: true } && getter.ReturnType == typeof(int)).IsTrue();
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(serialization?.Visibility).IsEqualTo(DesignerSerializationVisibility.Hidden);
        await Assert.That(obsolete?.Message).IsEqualTo("PersistId is an obsolete property and may be removed in a future release.  The value of this property is not defined.");
        await Assert.That(obsolete is { IsError: false }).IsTrue();
    }

    /// <summary>Preserves the default zero value and accepts assigned negative, zero, and maximum integers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalSetterStoresUnvalidatedIntegerValues()
    {
        var element = new UIElement();
        var property = typeof(UIElement).GetProperty(PersistIdPropertyName, BindingFlags.Instance | BindingFlags.Public)!;
        var setter = typeof(UIElement).GetMethod(PersistIdSetterMethodName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The internal SetPersistId method was not found.");

        await Assert.That(property.GetValue(element)).IsEqualTo(DefaultPersistId);
        await Assert.That(setter.IsAssembly && setter.ReturnType == typeof(void)).IsTrue();
        foreach (var value in new[] { NegativePersistId, DefaultPersistId, MaximumPersistId })
        {
            _ = setter.Invoke(element, [value]);
            await Assert.That(property.GetValue(element)).IsEqualTo(value);
        }
    }

    /// <summary>Confirms the property and its internal assignment method do not impose a thread access check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterAndInternalSetterDoNotVerifyAccess()
    {
        var element = new UIElement();
        var property = typeof(UIElement).GetProperty(PersistIdPropertyName, BindingFlags.Instance | BindingFlags.Public)!;
        var setter = typeof(UIElement).GetMethod(PersistIdSetterMethodName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        Exception? failure = null;
        var observed = 0;
        var worker = new Thread(() =>
        {
            try
            {
                _ = setter.Invoke(element, [MaximumPersistId]);
                observed = (int)property.GetValue(element)!;
            }
            catch (Exception error)
            {
                failure = error;
            }
        });

        worker.Start();
        worker.Join();
        await Assert.That(failure).IsNull();
        await Assert.That(observed).IsEqualTo(MaximumPersistId);
    }
}

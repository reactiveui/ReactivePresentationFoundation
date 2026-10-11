// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF setter property and value validation order.</summary>
public sealed class SetterValidationParityTests
{
    /// <summary>A valid width used by the setter scenarios.</summary>
    private const double Width = 12;

    /// <summary>Both constructors reject Name and retain the shared content-element property identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsRejectNameProperty()
    {
        var property = FrameworkElement.NameProperty;
        var shared = ReferenceEquals(property, FrameworkContentElement.NameProperty);
        var ordinary = Capture(() => _ = new Setter(property, "name"));
        var targeted = Capture(() => _ = new Setter(property, "name", "part"));
        var content = Capture(static () => _ = new Setter(FrameworkContentElement.NameProperty, "name"));

        await Assert.That(shared).IsTrue();
        await Assert.That(ordinary).IsTypeOf<InvalidOperationException>();
        await Assert.That(targeted).IsTypeOf<InvalidOperationException>();
        await Assert.That(content).IsTypeOf<InvalidOperationException>();
        await Assert.That(ordinary!.Message).IsEqualTo("'Name' property cannot be set in the current element's Style.");
        await Assert.That(targeted!.Message).IsEqualTo(ordinary.Message);
        await Assert.That(content!.Message).IsEqualTo(ordinary.Message);
    }

    /// <summary>Constructor value validation occurs before null, read-only or Name property validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorRejectsUnsetBeforePropertyValidation()
    {
        var missing = Capture(static () => _ = new Setter(null!, DependencyProperty.UnsetValue));
        var readOnly = Capture(static () => _ = new Setter(UIElement.IsVisibleProperty, DependencyProperty.UnsetValue));
        var name = Capture(static () => _ = new Setter(FrameworkElement.NameProperty, DependencyProperty.UnsetValue, "part"));
        var nullProperty = Capture(static () => _ = new Setter(null!, Width));

        await Assert.That(missing).IsTypeOf<ArgumentException>();
        await Assert.That(readOnly).IsTypeOf<ArgumentException>();
        await Assert.That(name).IsTypeOf<ArgumentException>();
        await Assert.That(missing!.Message).IsEqualTo("Cannot unset a Setter value.");
        await Assert.That(readOnly!.Message).IsEqualTo(missing.Message);
        await Assert.That(name!.Message).IsEqualTo(missing.Message);
        await Assert.That(nullProperty).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)nullProperty!).ParamName).IsEqualTo("property");
    }

    /// <summary>Rejected assignments preserve the previous valid property and value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedPropertyAssignmentsLeaveSetterUnchanged()
    {
        var setter = new DerivedSetter { Property = FrameworkElement.WidthProperty, Value = Width };
        var missing = Capture(() => setter.Property = null!);
        var readOnly = Capture(() => setter.Property = UIElement.IsVisibleProperty);
        var name = Capture(() => setter.Property = FrameworkElement.NameProperty);
        var retainedProperty = setter.Property;
        var retainedValue = setter.Value;

        await Assert.That(missing).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)missing!).ParamName).IsEqualTo("property");
        await Assert.That(readOnly).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)readOnly!).ParamName).IsNull();
        await Assert.That(readOnly.Message).IsEqualTo("'DerivedSetter' object cannot specify value for read-only property 'IsVisible'.");
        await Assert.That(name).IsTypeOf<InvalidOperationException>();
        await Assert.That(retainedProperty).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That(retainedValue).IsEqualTo(Width);
    }

    /// <summary>Invalid property and unset-value checks precede the sealed-state check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationPrecedesSealedState()
    {
        var setter = new Setter(FrameworkElement.WidthProperty, Width);
        var style = new Style(typeof(Border));
        style.Setters.Add(setter);
        style.Seal();
        var missing = Capture(() => setter.Property = null!);
        var readOnly = Capture(() => setter.Property = UIElement.IsVisibleProperty);
        var name = Capture(() => setter.Property = FrameworkElement.NameProperty);
        var valid = Capture(() => setter.Property = FrameworkElement.HeightProperty);
        var unset = Capture(() => setter.Value = DependencyProperty.UnsetValue);
        var retainedProperty = setter.Property;
        var retainedValue = setter.Value;
        var sealedState = setter.IsSealed;

        await Assert.That(missing).IsTypeOf<ArgumentNullException>();
        await Assert.That(readOnly).IsTypeOf<ArgumentException>();
        await Assert.That(name).IsTypeOf<InvalidOperationException>();
        await Assert.That(name!.Message).IsEqualTo("'Name' property cannot be set in the current element's Style.");
        await Assert.That(valid).IsTypeOf<InvalidOperationException>();
        await Assert.That(unset).IsTypeOf<ArgumentException>();
        await Assert.That(unset!.Message).IsEqualTo("Cannot unset a Setter value.");
        await Assert.That(retainedProperty).IsSameReferenceAs(FrameworkElement.WidthProperty);
        await Assert.That(retainedValue).IsEqualTo(Width);
        await Assert.That(sealedState).IsTrue();
    }

    /// <summary>Captures an immediate setter failure.</summary>
    /// <param name="action">The action to invoke.</param>
    /// <returns>The original exception, or null.</returns>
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

    /// <summary>Provides a distinct runtime type for diagnostics.</summary>
    private sealed class DerivedSetter : Setter;
}

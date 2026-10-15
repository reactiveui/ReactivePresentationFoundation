// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises actual setter ownership, sealing, validation and thread boundaries.</summary>
public sealed class StyleSealingTests
{
    /// <summary>The ordinary width applied by a style.</summary>
    private const double StyledWidth = 42;

    /// <summary>The width applied while a trigger matches.</summary>
    private const double TriggerWidth = 84;

    /// <summary>Explicit sealing includes inherited setters and all trigger definitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealMakesTheWholeDefinitionGraphImmutable()
    {
        var inheritedSetter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        var inherited = new Style(typeof(FrameworkElement));
        inherited.Setters.Add(inheritedSetter);
        var triggerSetter = new Setter(FrameworkElement.WidthProperty, TriggerWidth);
        var condition = new Condition { Property = FrameworkElement.HeightProperty, Value = StyledWidth };
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(condition);
        trigger.Setters.Add(triggerSetter);
        var style = new Style(typeof(FrameworkElement), inherited);
        style.Triggers.Add(trigger);
        style.Seal();
        style.Seal();
        var sealedGraph = style.IsSealed && inherited.IsSealed && inheritedSetter.IsSealed &&
            triggerSetter.IsSealed && style.Setters.IsSealed && inherited.Setters.IsSealed && trigger.Setters.IsSealed;
        var element = new FrameworkElement { Style = style, Height = StyledWidth };
        var triggered = element.Width;
        element.Height = 0;
        var restored = element.Width;
        await Assert.That(sealedGraph).IsTrue();
        await Assert.That(style.Dispatcher is null).IsTrue();
        await Assert.That(() => style.BasedOn = null).Throws<InvalidOperationException>();
        await Assert.That(() => inherited.TargetType = typeof(Border)).Throws<InvalidOperationException>();
        await Assert.That(() => inheritedSetter.Value = 0D).Throws<InvalidOperationException>();
        await Assert.That(() => triggerSetter.TargetName = "part").Throws<InvalidOperationException>();
        await Assert.That(() => trigger.Conditions.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => condition.Value = 0D).Throws<InvalidOperationException>();
        await Assert.That(() => trigger.Setters.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => style.Triggers.Clear()).Throws<InvalidOperationException>();
        await Assert.That(triggered).IsEqualTo(TriggerWidth);
        await Assert.That(restored).IsEqualTo(StyledWidth);
    }

    /// <summary>Real explicit and implicit application seals the original definition objects.</summary>
    /// <param name="implicitStyle">Whether the style is resolved through resources.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstApplicationSealsTheOriginalStyle(bool implicitStyle)
    {
        var setter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        var element = new FrameworkElement();
        if (implicitStyle)
        {
            element.Resources[typeof(FrameworkElement)] = style;
        }
        else
        {
            element.Style = style;
        }

        var width = element.Width;
        var sealedGraph = style.IsSealed && setter.IsSealed && style.Setters.IsSealed;
        await Assert.That(width).IsEqualTo(StyledWidth);
        await Assert.That(sealedGraph).IsTrue();
        await Assert.That(() => style.Setters.Add(new Setter(FrameworkElement.HeightProperty, StyledWidth))).Throws<InvalidOperationException>();
        await Assert.That(() => style.Setters[0] = new Setter(FrameworkElement.WidthProperty, 0D)).Throws<InvalidOperationException>();
        await Assert.That(() => style.Setters.RemoveAt(0)).Throws<InvalidOperationException>();
        await Assert.That(() => style.Setters.Clear()).Throws<InvalidOperationException>();
    }

    /// <summary>A collection owns entries without assigning them an exclusive parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedSettersAndIndependentCollectionsHaveRealLifetimes()
    {
        var setter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        var independent = new SetterBaseCollection { setter };
        var first = new Style(typeof(FrameworkElement));
        var second = new Style(typeof(FrameworkElement));
        first.Setters.Add(setter);
        second.Setters.Add(setter);
        first.Seal();
        independent.Clear();
        second.Setters.Add(new Setter(FrameworkElement.HeightProperty, StyledWidth));
        second.Seal();
        var element = new FrameworkElement { Style = second };
        await Assert.That(independent.IsSealed).IsFalse();
        await Assert.That(independent.Count).IsEqualTo(0);
        await Assert.That(element.Width).IsEqualTo(StyledWidth);
        await Assert.That(element.Height).IsEqualTo(StyledWidth);
    }

    /// <summary>Reference-documented validation rejects null/read-only properties and UnsetValue.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetterValidationPreservesUnassignedAndRetryStates()
    {
        var setter = new Setter();
        var defaultUnset = ReferenceEquals(setter.Value, DependencyProperty.UnsetValue);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        Exception? incomplete = null;
        try
        {
            style.Seal();
        }
        catch (InvalidOperationException failure)
        {
            incomplete = failure;
        }

        var mutableAfterFailure = !style.IsSealed && !style.Setters.IsSealed && !setter.IsSealed;
        setter.Property = FrameworkElement.WidthProperty;
        setter.Value = StyledWidth;
        style.Seal();
        var key = DependencyProperty.RegisterReadOnly("ReadOnlySetterProbe", typeof(double), typeof(StyleSealingTests), new(0D));
        await Assert.That(defaultUnset).IsTrue();
        await Assert.That(incomplete is not null).IsTrue();
        await Assert.That(mutableAfterFailure).IsTrue();
        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(static () => new Setter(null!, 0D)).Throws<ArgumentNullException>();
        await Assert.That(() => new Setter(key.DependencyProperty, 0D)).Throws<ArgumentException>();
        await Assert.That(static () => new Setter(FrameworkElement.WidthProperty, DependencyProperty.UnsetValue)).Throws<ArgumentException>();
        await Assert.That(static () => new SetterBaseCollection().Add(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>User value validation cannot edit or recursively seal a partially checked graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatorReentryAndExactFailuresLeaveTheGraphRetryable()
    {
        const int ExpectedBlockedEdits = 3;
        Action? validate = null;
        var property = DependencyProperty.Register("GuardedSetterProbe", typeof(double), typeof(StyleSealingTests), new(0D), _ =>
        {
            validate?.Invoke();
            return true;
        });
        var setter = new Setter(property, StyledWidth);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        var failure = new InvalidOperationException("The actual validator failed.");
        validate = () => throw failure;
        Exception? actual = null;
        try
        {
            style.Seal();
        }
        catch (Exception error)
        {
            actual = error;
        }

        var blockedEdits = 0;
        Action[] mutations = [() => setter.Value = 0D, style.Setters.Clear, style.Seal];
        validate = () =>
        {
            foreach (var mutation in mutations)
            {
                try
                {
                    mutation();
                }
                catch (InvalidOperationException)
                {
                    blockedEdits++;
                }
            }
        };
        style.Seal();
        await Assert.That(ReferenceEquals(actual, failure)).IsTrue();
        await Assert.That(blockedEdits).IsEqualTo(ExpectedBlockedEdits);
        await Assert.That(style.IsSealed && setter.IsSealed).IsTrue();
        await Assert.That(setter.Value).IsEqualTo(StyledWidth);
    }

    /// <summary>Invalid inheritance and target declarations cannot leave a partially sealed graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedGraphValidationCanBeCorrectedBeforeApplication()
    {
        var first = new Style(typeof(FrameworkElement));
        var second = new Style(typeof(FrameworkElement), first);
        first.BasedOn = second;
        Exception? cycle = null;
        try
        {
            second.Seal();
        }
        catch (InvalidOperationException failure)
        {
            cycle = failure;
        }

        var retryable = !first.IsSealed && !second.IsSealed;
        first.BasedOn = null;
        second.Setters.Add(new Setter(FrameworkElement.WidthProperty, StyledWidth));
        second.Seal();
        var invalid = new Style(typeof(string));
        var element = new FrameworkElement { Style = second };
        Exception? target = null;
        try
        {
            element.Style = invalid;
        }
        catch (ArgumentException failure)
        {
            target = failure;
        }

        var width = element.Width;
        await Assert.That(cycle is not null && retryable).IsTrue();
        await Assert.That(first.IsSealed && second.IsSealed).IsTrue();
        await Assert.That(target is not null && !invalid.IsSealed).IsTrue();
        await Assert.That(width).IsEqualTo(StyledWidth);
    }

    /// <summary>Mutable definitions retain dispatcher ownership, while sealed definitions can be shared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedStyleTransfersAcrossThreadsWithFrozenBrushValues()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, brush));
        Exception? foreignMutable = null;
        var firstWorker = new Thread(() =>
        {
            try
            {
                style.Seal();
            }
            catch (Exception failure)
            {
                foreignMutable = failure;
            }
        });
        firstWorker.Start();
        firstWorker.Join();
        style.Seal();
        Exception? sharedFailure = null;
        var sharedBrush = false;
        var secondWorker = new Thread(() =>
        {
            try
            {
                var border = new Border { Style = style };
                sharedBrush = ReferenceEquals(border.Background, brush) && style.CheckAccess();
            }
            catch (Exception failure)
            {
                sharedFailure = failure;
            }
        });
        secondWorker.Start();
        secondWorker.Join();
        await Assert.That(foreignMutable is InvalidOperationException).IsTrue();
        await Assert.That(sharedFailure is null).IsTrue();
        await Assert.That(sharedBrush && brush.IsFrozen).IsTrue();
    }

    /// <summary>Unsupported per-instance values fail explicitly and leave structural definitions retryable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnfreezableSetterValueIsRejectedWithoutPublishingASealedStyle()
    {
        var value = new UnfreezableSetterValue();
        var property = DependencyProperty.RegisterAttached("UnfreezableStyleValue", typeof(object), typeof(StyleSealingTests));
        var setter = new Setter(property, value);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        Exception? failure = null;
        try
        {
            style.Seal();
        }
        catch (NotSupportedException error)
        {
            failure = error;
        }

        var retryable = !style.IsSealed && !setter.IsSealed && !value.IsFrozen;
        var literal = new object();
        setter.Value = literal;
        style.Seal();
        var element = new FrameworkElement { Style = style };
        await Assert.That(failure is not null && retryable).IsTrue();
        await Assert.That(ReferenceEquals(element.GetValue(property), literal)).IsTrue();
    }

    /// <summary>Object-typed properties must not silently install an unsupported Binding as literal data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingSetterOnObjectPropertyFailsExplicitlyAndRemainsRetryable()
    {
        var binding = new Binding(nameof(FrameworkElement.Name));
        var property = DependencyProperty.RegisterAttached("ExpressionStyleValue", typeof(object), typeof(StyleSealingTests));
        var setter = new Setter(property, binding);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(setter);
        Exception? failure = null;
        try
        {
            style.Seal();
        }
        catch (NotSupportedException error)
        {
            failure = error;
        }

        var retryable = !style.IsSealed && !setter.IsSealed;
        var literal = new object();
        setter.Value = literal;
        var first = new FrameworkElement { Style = style };
        var second = new FrameworkElement { Style = style };
        await Assert.That(failure is not null && retryable).IsTrue();
        await Assert.That(ReferenceEquals(first.GetValue(property), literal)).IsTrue();
        await Assert.That(ReferenceEquals(second.GetValue(property), literal)).IsTrue();
    }

    /// <summary>An inactive style trigger must reject a named setter before sealing, allowing repair and retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InactiveStyleTriggerNamedSetterIsRejectedBeforeSealingAndCanBeRepaired()
    {
        var setter = new Setter(FrameworkElement.WidthProperty, TriggerWidth, "templatePart");
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = StyledWidth };
        trigger.Setters.Add(setter);
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, StyledWidth));
        style.Triggers.Add(trigger);
        Exception? failure = null;
        try
        {
            style.Seal();
        }
        catch (InvalidOperationException error)
        {
            failure = error;
        }

        var retryable = !style.IsSealed && !setter.IsSealed && !trigger.Setters.IsSealed;
        setter.TargetName = null;
        style.Seal();
        var element = new FrameworkElement { Style = style };
        var inactive = element.Width;
        element.Height = StyledWidth;
        var active = element.Width;
        element.Height = 0;
        var restored = element.Width;
        await Assert.That(failure is not null && retryable).IsTrue();
        await Assert.That(inactive).IsEqualTo(StyledWidth);
        await Assert.That(active).IsEqualTo(TriggerWidth);
        await Assert.That(restored).IsEqualTo(StyledWidth);
    }

    /// <summary>Mutable template definitions must recheck unsupported expressions when an inactive trigger activates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateSetterBindingMutationIsRejectedAtActivationAndCanBeRepaired()
    {
        const string PartName = "mutableTemplatePart";
        var property = DependencyProperty.RegisterAttached("TemplateExpressionValue", typeof(object), typeof(StyleSealingTests));
        var literal = new object();
        var setter = new Setter(property, literal, PartName);
        var child = new FrameworkElement { Name = PartName };
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => child };
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = StyledWidth };
        trigger.Setters.Add(setter);
        template.Triggers.Add(trigger);
        var control = new Control { Template = template };
        var applied = control.ApplyTemplate();
        var binding = new Binding(nameof(FrameworkElement.Name));
        setter.Value = binding;
        Exception? failure = null;
        try
        {
            control.Height = StyledWidth;
        }
        catch (NotSupportedException error)
        {
            failure = error;
        }

        var installedBinding = ReferenceEquals(child.GetValue(property), binding);
        setter.Value = literal;
        control.Height = 0;
        control.Height = StyledWidth;
        var repaired = ReferenceEquals(child.GetValue(property), literal);
        await Assert.That(applied && failure is not null).IsTrue();
        await Assert.That(installedBinding).IsFalse();
        await Assert.That(repaired && !setter.IsSealed).IsTrue();
    }

    /// <summary>Represents a value whose actual freeze check requires per-instance handling.</summary>
    private sealed class UnfreezableSetterValue : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new UnfreezableSetterValue();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking) => false;
    }
}

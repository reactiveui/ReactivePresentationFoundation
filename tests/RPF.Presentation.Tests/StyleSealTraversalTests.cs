// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks observable sealing across small, shared and larger definition graphs.</summary>
public sealed class StyleSealTraversalTests
{
    /// <summary>The ordinary styled width.</summary>
    private const double StyledWidth = 42D;

    /// <summary>The triggered styled width.</summary>
    private const double TriggerWidth = 84D;

    /// <summary>The height that activates both triggers.</summary>
    private const double TriggerHeight = 12D;

    /// <summary>The width of an independently sealed style.</summary>
    private const double IndependentWidth = 17D;

    /// <summary>The value used after a failed seal is repaired.</summary>
    private const double RepairedValue = 43D;

    /// <summary>The number of triggers sharing definitions.</summary>
    private const int SharedTriggerCount = 2;

    /// <summary>The initial and shared-table setter occurrences outside trigger collections.</summary>
    private const int NonTriggerSetterOccurrences = 5;

    /// <summary>Different graph sizes retain every setter and its actual application order.</summary>
    /// <param name="count">The number of distinct setter definitions.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(128)]
    public async Task DistinctSetterGraphsSealAndApplyInOrder(int count)
    {
        var style = new Style(typeof(FrameworkElement));
        for (var index = 0; index < count; index++)
        {
            style.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)index));
        }

        style.Seal();
        var allSealed = style.IsSealed && style.Setters.IsSealed;
        foreach (var setter in style.Setters)
        {
            allSealed &= setter.IsSealed;
        }

        var element = new FrameworkElement { Style = style };
        await Assert.That(allSealed).IsTrue();
        await Assert.That(element.Width).IsEqualTo(count - 1D);
        await Assert.That(() => ((Setter)style.Setters[count - 1]).Value = 0D).Throws<InvalidOperationException>();
    }

    /// <summary>Cycles at several depths fail after the root definitions seal and before inherited definitions are visited.</summary>
    /// <param name="depth">The inheritance depth.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(32)]
    [Arguments(128)]
    public async Task DeepCycleFailureSealsOnlyTheCurrentLocalDefinitions(int depth)
    {
        var styles = CreateChain(depth);
        var root = styles[^1];
        styles[0].BasedOn = root;
        var failure = Capture(root.Seal);
        var retryable = !root.IsSealed && root.Setters.IsSealed && root.Setters[0].IsSealed;
        foreach (var style in styles)
        {
            if (!ReferenceEquals(style, root))
            {
                retryable &= !style.IsSealed && !style.Setters.IsSealed && !style.Setters[0].IsSealed;
                ((Setter)style.Setters[0]).Value = StyledWidth;
            }
        }

        styles[0].BasedOn = null;
        root.Seal();
        var sealedGraph = Array.TrueForAll(styles, static style => style.IsSealed && style.Setters.IsSealed && style.Setters[0].IsSealed);
        var element = new FrameworkElement { Style = root };
        await Assert.That(failure is InvalidOperationException && retryable && sealedGraph).IsTrue();
        await Assert.That(element.Width).IsEqualTo(depth - 1D);
    }

    /// <summary>Sharing real setters and conditions retains reference identity and validates each setter occurrence.</summary>
    /// <param name="padding">The number of other setters before a shared definition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(12)]
    public async Task SharedTriggerDefinitionsValidateEachOccurrenceAndKeepActualBehavior(int padding)
    {
        var validations = 0;
        var property = DependencyProperty.RegisterAttached($"SharedSeal{Guid.NewGuid():N}", typeof(double), typeof(StyleSealTraversalTests), new(0D), _ =>
        {
            validations++;
            return true;
        });
        var sharedSetter = new IdentitySetter(property, StyledWidth);
        var sharedCondition = new Condition { Property = FrameworkElement.HeightProperty, Value = TriggerHeight };
        var inherited = new Style(typeof(FrameworkElement));
        for (var index = 0; index < padding; index++)
        {
            inherited.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)index));
        }

        inherited.Setters.Add(sharedSetter);
        var style = new Style(typeof(FrameworkElement), inherited);
        style.Setters.Add(sharedSetter);
        for (var index = 0; index < SharedTriggerCount; index++)
        {
            var trigger = new MultiTrigger();
            trigger.Conditions.Add(sharedCondition);
            trigger.Setters.Add(sharedSetter);
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerWidth));
            style.Triggers.Add(trigger);
        }

        validations = 0;
        style.Seal();
        var sealValidations = validations;
        var identityCalls = sharedSetter.EqualityCalls + sharedSetter.HashCalls;
        var element = new FrameworkElement { Style = style, Height = TriggerHeight };
        var active = Math.Abs(element.Width - TriggerWidth) < double.Epsilon && Equals(element.GetValue(property), StyledWidth);
        element.Height = 0D;
        var inactive = Equals(element.GetValue(property), StyledWidth);
        await Assert.That(sealValidations).IsEqualTo(SharedTriggerCount + NonTriggerSetterOccurrences);
        await Assert.That(identityCalls).IsEqualTo(0);
        await Assert.That(style.IsSealed && inherited.IsSealed && sharedSetter.IsSealed && active && inactive).IsTrue();
        await Assert.That(() => sharedCondition.Value = 0D).Throws<InvalidOperationException>();
    }

    /// <summary>Setter failure retains earlier sealed siblings while callbacks can seal an inherited style independently.</summary>
    /// <param name="padding">The number of setters before the failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(8)]
    [Arguments(64)]
    public async Task ThrowingValidatorRetainsCompletedPhasesAndPermitsSetterRepair(int padding)
    {
        Action? validate = null;
        var property = DependencyProperty.RegisterAttached($"ThrowingSeal{Guid.NewGuid():N}", typeof(double), typeof(StyleSealTraversalTests), new(0D), _ =>
        {
            validate?.Invoke();
            return true;
        });
        var brush = new SolidColorBrush(Colors.Red);
        var inherited = new Style(typeof(Border));
        var brushSetter = new Setter(Border.BackgroundProperty, brush);
        inherited.Setters.Add(brushSetter);
        var style = new Style(typeof(Border), inherited);
        for (var index = 0; index < padding; index++)
        {
            style.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)index));
        }

        var failingSetter = new Setter(property, StyledWidth);
        style.Setters.Add(failingSetter);
        var untouchedTrigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = TriggerHeight };
        style.Triggers.Add(untouchedTrigger);
        var resources = style.Resources;
        var independent = new Style(typeof(FrameworkElement));
        independent.Setters.Add(new Setter(FrameworkElement.WidthProperty, IndependentWidth));
        var original = new InvalidOperationException("The actual seal validator failed.");
        var callbackSawExpectedPhase = false;
        validate = () =>
        {
            callbackSawExpectedPhase = IsExpectedSetterCallbackPhase(style, inherited, brushSetter, failingSetter, resources);
            untouchedTrigger.Value = 0D;
            style.TargetType = typeof(Border);
            failingSetter.Value = RepairedValue;
            resources["duringSetter"] = StyledWidth;
            inherited.Seal();
            independent.Seal();
            throw original;
        };
        var failure = Capture(style.Seal);
        validate = null;
        var partialFailure = HasExpectedPartialFailure(style, inherited, failingSetter, brushSetter, resources);

        await Assert.That(() => style.Setters.Clear()).Throws<InvalidOperationException>();
        style.Seal();
        var element = new Border { Style = style };
        await Assert.That(ReferenceEquals(failure, original)).IsTrue();
        await Assert.That(callbackSawExpectedPhase).IsTrue();
        await Assert.That(partialFailure).IsTrue();
        await Assert.That(independent.IsSealed).IsTrue();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(element.Background, brush)).IsTrue();
        await Assert.That(element.GetValue(property)).IsEqualTo(RepairedValue);
    }

    /// <summary>Derived style equality participates in canonical loop detection after local definitions seal.</summary>
    /// <param name="depth">The number of independently identifiable derived styles.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(32)]
    public async Task DerivedStyleValueEqualityParticipatesInLoopDetection(int depth)
    {
        var inherited = new Style(typeof(FrameworkElement));
        var styles = new IdentityStyle[depth];
        for (var index = 0; index < depth; index++)
        {
            var style = new IdentityStyle(typeof(FrameworkElement), inherited);
            style.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)index));
            styles[index] = style;
            inherited = style;
        }

        await Assert.That(() => styles[^1].Seal()).Throws<InvalidOperationException>();
        var coherent = Array.TrueForAll(styles, static style => !style.IsSealed && style.HashCalls == 0);
        await Assert.That(coherent).IsTrue();
        await Assert.That(styles[^1].Setters[0].IsSealed).IsTrue();
        await Assert.That(styles[^1].EqualityCalls).IsEqualTo(1);
        for (var index = 0; index < depth - 1; index++)
        {
            await Assert.That(styles[index].Setters[0].IsSealed).IsFalse();
            await Assert.That(styles[index].EqualityCalls).IsEqualTo(0);
        }
    }

    /// <summary>Checks the source phase visible from a failing setter validator.</summary>
    /// <param name="style">The containing style.</param>
    /// <param name="inherited">The base style not yet visited.</param>
    /// <param name="brushSetter">The inherited setter not yet visited.</param>
    /// <param name="failingSetter">The setter currently validating.</param>
    /// <param name="resources">The dictionary whose phase has not started.</param>
    /// <returns>Whether only the containing setter collection has sealed.</returns>
    private static bool IsExpectedSetterCallbackPhase(Style style, Style inherited, Setter brushSetter, Setter failingSetter, ResourceDictionary resources) =>
        !style.IsSealed && !inherited.IsSealed && !brushSetter.IsSealed && !failingSetter.IsSealed && style.Setters.IsSealed && !resources.IsReadOnly;

    /// <summary>Checks completed and untouched definitions after the validator throws.</summary>
    /// <param name="style">The containing style.</param>
    /// <param name="inherited">The independently sealed inherited style.</param>
    /// <param name="failingSetter">The setter whose validation failed.</param>
    /// <param name="brushSetter">The completed inherited setter.</param>
    /// <param name="resources">The dictionary not yet sealed.</param>
    /// <returns>Whether completed phases persist and later phases remain mutable.</returns>
    private static bool HasExpectedPartialFailure(Style style, Style inherited, SetterBase failingSetter, SetterBase brushSetter, ResourceDictionary resources)
    {
        if (style.IsSealed || !inherited.IsSealed || failingSetter.IsSealed || !brushSetter.IsSealed || !style.Setters.IsSealed || resources.IsReadOnly)
        {
            return false;
        }

        foreach (var definition in style.Setters)
        {
            if (!ReferenceEquals(definition, failingSetter) && !definition.IsSealed)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Builds independent definitions at every inheritance level.</summary>
    /// <param name="depth">The number of styles.</param>
    /// <returns>The styles ordered from base to most derived.</returns>
    private static Style[] CreateChain(int depth)
    {
        var styles = new Style[depth];
        for (var index = 0; index < depth; index++)
        {
            var style = index == 0 ? new Style(typeof(FrameworkElement)) : new Style(typeof(FrameworkElement), styles[index - 1]);
            style.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)index));
            styles[index] = style;
        }

        return styles;
    }

    /// <summary>Captures the actual public failure without replacing it.</summary>
    /// <param name="action">The actual graph operation.</param>
    /// <returns>The original exception, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Counts deliberately colliding value equality so graph membership must retain reference semantics.</summary>
    /// <param name="property">The actual setter property.</param>
    /// <param name="value">The actual setter value.</param>
    private sealed class IdentitySetter(DependencyProperty property, object value) : Setter(property, value)
    {
        /// <summary>Gets the number of value equality calls.</summary>
        internal int EqualityCalls { get; private set; }

        /// <summary>Gets the number of value hashing calls.</summary>
        internal int HashCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return true;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => RecordHashCall();

        /// <summary>Records a value hash observation independently of the deliberately constant hash.</summary>
        /// <returns>The deliberately colliding constant.</returns>
        private int RecordHashCall()
        {
            HashCalls++;
            return 0;
        }
    }

    /// <summary>Counts deliberately colliding value equality on inheritance ancestors.</summary>
    /// <param name="type">The actual target type.</param>
    /// <param name="inherited">The actual base style.</param>
    private sealed class IdentityStyle(Type type, Style inherited) : Style(type, inherited)
    {
        /// <summary>Gets the number of value equality calls.</summary>
        internal int EqualityCalls { get; private set; }

        /// <summary>Gets the number of value hashing calls.</summary>
        internal int HashCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return true;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => RecordHashCall();

        /// <summary>Records a value hash observation independently of the deliberately constant hash.</summary>
        /// <returns>The deliberately colliding constant.</returns>
        private int RecordHashCall()
        {
            HashCalls++;
            return 0;
        }
    }
}

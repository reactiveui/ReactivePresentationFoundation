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

    /// <summary>The number of independently guarded reentrant mutations.</summary>
    private const int BlockedMutations = 5;

    /// <summary>The number of triggers sharing definitions.</summary>
    private const int SharedTriggerCount = 2;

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

    /// <summary>Cycles at several depths release every guard and permit a real repaired application.</summary>
    /// <param name="depth">The inheritance depth.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(32)]
    [Arguments(128)]
    public async Task DeepCycleFailureLeavesEveryDefinitionRepairable(int depth)
    {
        var styles = CreateChain(depth);
        var root = styles[^1];
        styles[0].BasedOn = root;
        var failure = Capture(root.Seal);
        var retryable = Array.TrueForAll(styles, static style => !style.IsSealed && !style.Setters.IsSealed && !style.Setters[0].IsSealed);
        foreach (var style in styles)
        {
            ((Setter)style.Setters[0]).Value = StyledWidth;
        }

        styles[0].BasedOn = null;
        root.Seal();
        var sealedGraph = Array.TrueForAll(styles, static style => style.IsSealed && style.Setters.IsSealed && style.Setters[0].IsSealed);
        var element = new FrameworkElement { Style = root };
        await Assert.That(failure is InvalidOperationException && retryable && sealedGraph).IsTrue();
        await Assert.That(element.Width).IsEqualTo(StyledWidth);
    }

    /// <summary>Sharing real setters and conditions must not look like an ancestry cycle or repeat validation.</summary>
    /// <param name="padding">The number of other setters before a shared definition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(12)]
    public async Task SharedTriggerDefinitionsValidateOnceAndKeepActualBehavior(int padding)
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
        await Assert.That(sealValidations).IsEqualTo(1);
        await Assert.That(identityCalls).IsEqualTo(0);
        await Assert.That(style.IsSealed && inherited.IsSealed && sharedSetter.IsSealed && active && inactive).IsTrue();
        await Assert.That(() => sharedCondition.Value = 0D).Throws<InvalidOperationException>();
    }

    /// <summary>Validation failure preserves its identity and frees the graph while independent sealing remains possible.</summary>
    /// <param name="padding">The number of ordinary setters in the graph.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(8)]
    [Arguments(64)]
    public async Task ThrowingValidatorReentryRollsBackGuardsAndKeepsFreezeSideEffects(int padding)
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
        var independent = new Style(typeof(FrameworkElement));
        independent.Setters.Add(new Setter(FrameworkElement.WidthProperty, IndependentWidth));
        var original = new InvalidOperationException("The actual seal validator failed.");
        var blocked = 0;
        validate = () =>
        {
            foreach (var change in (Action[])[style.Seal, inherited.Seal, () => brushSetter.Value = Brushes.Blue, () => failingSetter.Value = 0D, style.Setters.Clear])
            {
                if (Capture(change) is InvalidOperationException)
                {
                    blocked++;
                }
            }

            independent.Seal();
            throw original;
        };
        var failure = Capture(style.Seal);
        validate = null;
        var retryable = !style.IsSealed && !inherited.IsSealed && !failingSetter.IsSealed && !brushSetter.IsSealed && !style.Setters.IsSealed;
        failingSetter.Value = RepairedValue;
        style.Seal();
        var element = new Border { Style = style };
        await Assert.That(ReferenceEquals(failure, original) && retryable && independent.IsSealed && brush.IsFrozen).IsTrue();
        await Assert.That(blocked).IsEqualTo(BlockedMutations);
        await Assert.That(ReferenceEquals(element.Background, brush) && Equals(element.GetValue(property), RepairedValue)).IsTrue();
    }

    /// <summary>Derived value equality must never collapse distinct definitions or active ancestors.</summary>
    /// <param name="depth">The number of independently identifiable derived styles.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(32)]
    public async Task DerivedStyleValueEqualityDoesNotParticipateInSealing(int depth)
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

        styles[^1].Seal();
        var coherent = Array.TrueForAll(styles, static style => style.IsSealed && style.Setters[0].IsSealed && style.EqualityCalls == 0 && style.HashCalls == 0);
        await Assert.That(coherent).IsTrue();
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

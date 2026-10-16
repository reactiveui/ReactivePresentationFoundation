// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks older raw source commits underneath newer current-value requests.</summary>
[NotInParallel]
public sealed class CurrentValueSourceAuthorityTests
{
    /// <summary>The older raw value.</summary>
    private const int Original = 1;

    /// <summary>The newer current value.</summary>
    private const int Current = 2;

    /// <summary>The inherited value initially masked by higher sources.</summary>
    private const int Inherited = 7;

    /// <summary>An explicit style above default styles.</summary>
    private const int ExplicitStyle = 4;

    /// <summary>Names the actual inherited source consistently across the matrix.</summary>
    private const string InheritedLayer = "inherited";

    /// <summary>Every older raw layer remains recorded while a newer modifier tracks its actual source priority.</summary>
    /// <param name="layer">The accepted source layer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("local")]
    [Arguments("parent-template-trigger")]
    [Arguments("template")]
    [Arguments("style-trigger")]
    [Arguments("template-trigger")]
    [Arguments("style")]
    [Arguments(InheritedLayer)]
    public async Task PrePromotionWritePreservesNewerModifierAndRebasesItsOrigin(string layer)
    {
        var owner = new Owner();
        owner.Getting = () => owner.SetCurrentValue(Owner.ValueProperty, Current);
        owner.Assign(layer, Original);
        var first = owner.GetValue(Owner.ValueProperty);
        var localBefore = owner.ReadLocalValue(Owner.ValueProperty);
        owner.Assign(InheritedLayer, Inherited);
        var later = owner.GetValue(Owner.ValueProperty);
        owner.Clear(layer);
        var afterClear = owner.GetValue(Owner.ValueProperty);
        var localAfter = owner.ReadLocalValue(Owner.ValueProperty);
        await Assert.That(first).IsEqualTo(Current);
        await Assert.That(later).IsEqualTo(layer == InheritedLayer ? Inherited : Current);
        await Assert.That(afterClear).IsEqualTo(layer == InheritedLayer ? 0 : Inherited);
        await Assert.That(ReferenceEquals(localAfter, DependencyProperty.UnsetValue)).IsTrue();
        if (layer == "local")
        {
            await Assert.That(localBefore).IsEqualTo(Original);
            return;
        }

        await Assert.That(ReferenceEquals(localBefore, DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>An older inherited commit cannot guess an unresolved default-style source to be absent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrePromotionInheritedWritePreservesKnownDefaultStylePriority()
    {
        var owner = new Owner { DefaultStyle = Original };
        owner.Getting = () => owner.SetCurrentValue(Owner.ValueProperty, Current);
        owner.Assign(InheritedLayer, Original);
        owner.Assign(InheritedLayer, Inherited);
        var masked = owner.GetValue(Owner.ValueProperty);
        var rawUnset = ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue);
        owner.Assign("style", ExplicitStyle);
        var higher = owner.GetValue(Owner.ValueProperty);
        await Assert.That(masked).IsEqualTo(Current);
        await Assert.That(rawUnset).IsTrue();
        await Assert.That(higher).IsEqualTo(ExplicitStyle);
    }

    /// <summary>Provides all actual raw precedence layers without an artificial source map.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the value under each real precedence source.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new(0));

        /// <summary>Gets or sets one-shot getter reentry.</summary>
        public Action? Getting { get; set; }

        /// <summary>Gets or sets the virtual default-style source.</summary>
        public object? DefaultStyle { get; set; }

        /// <summary>Starts an actual raw source assignment before promotion and reentrant current-value creation.</summary>
        /// <param name="layer">The layer name.</param>
        /// <param name="value">The raw value.</param>
        public void Assign(string layer, int value)
        {
            Action<int> action = layer switch
            {
                "local" => candidate => SetValue(ValueProperty, candidate),
                "parent-template-trigger" => candidate => SetParentTemplateTriggerValue(ValueProperty, candidate),
                "template" => candidate => SetTemplateValue(ValueProperty, candidate),
                "style-trigger" => candidate => SetStyleTriggerValue(ValueProperty, candidate),
                "template-trigger" => candidate => SetTemplateTriggerValue(ValueProperty, candidate),
                "style" => candidate => SetStyleValue(ValueProperty, candidate),
                InheritedLayer => candidate => SetInheritedValue(ValueProperty, candidate),
                _ => throw new ArgumentException("Unknown raw layer.", nameof(layer)),
            };
            action(value);
        }

        /// <summary>Clears the exact older raw layer so previously masked inheritance can become visible.</summary>
        /// <param name="layer">The layer name.</param>
        public void Clear(string layer)
        {
            Action action = layer switch
            {
                "local" => () => ClearValue(ValueProperty),
                "parent-template-trigger" => () => ClearParentTemplateTriggerValue(ValueProperty),
                "template" => () => ClearTemplateValue(ValueProperty),
                "style-trigger" => () => ClearStyleTriggerValue(ValueProperty),
                "template-trigger" => () => ClearTemplateTriggerValue(ValueProperty),
                "style" => () => ClearStyleValue(ValueProperty),
                InheritedLayer => () => ClearInheritedValue(ValueProperty),
                _ => throw new ArgumentException("Unknown raw layer.", nameof(layer)),
            };
            action();
        }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var callback = Getting;
            Getting = null;
            callback?.Invoke();
            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            value = DefaultStyle;
            return value is not null;
        }
    }
}

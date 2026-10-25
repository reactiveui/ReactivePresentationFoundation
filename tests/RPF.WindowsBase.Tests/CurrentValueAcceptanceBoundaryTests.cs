// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks failed raw assignments cannot consume an already accepted current modifier.</summary>
[NotInParallel]
public sealed class CurrentValueAcceptanceBoundaryTests
{
    /// <summary>The accepted raw source.</summary>
    private const int Original = 1;

    /// <summary>The accepted nonlocal modifier.</summary>
    private const int Current = 2;

    /// <summary>The raw candidate whose preparation fails.</summary>
    private const int Candidate = 3;

    /// <summary>Failure before a raw dictionary write preserves both source and modifier even inside refresh.</summary>
    /// <param name="layer">The actual source being assigned.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("local")]
    [Arguments("parent-template-trigger")]
    [Arguments("template")]
    [Arguments("style-trigger")]
    [Arguments("template-trigger")]
    [Arguments("style")]
    [Arguments("inherited")]
    public async Task FailedRawAssignmentRetainsAcceptedCurrent(string layer)
    {
        var owner = new Owner();
        owner.Assign(layer, Original);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var failure = new InvalidOperationException("Original lookup failure.");
        var failures = new List<Exception>();
        owner.Coercing = value =>
        {
            owner.Getting = () => throw failure;
            try
            {
                owner.Assign(layer, Candidate);
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }

            return value;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var effective = owner.GetValue(Owner.ValueProperty);
        var projectedLocal = owner.ReadLocalValue(Owner.ValueProperty);
        var preservesRawSource = owner.CaptureRawSourceValues().Contains(Original);
        owner.CoerceValue(Owner.ValueProperty);
        var fresh = owner.GetValue(Owner.ValueProperty);
        owner.Clear(layer);
        await Assert.That(failures.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(failures[0], failure)).IsTrue();
        await Assert.That(effective).IsEqualTo(Current);
        await Assert.That(fresh).IsEqualTo(Current);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(0);
        await Assert.That(projectedLocal).IsEqualTo(Current);
        await Assert.That(preservesRawSource).IsTrue();
    }

    /// <summary>Failed local coercion preserves its accepted entry; independently accepted nonlocal sources retain their raw assignment.</summary>
    /// <param name="layer">The actual source being assigned.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("local")]
    [Arguments("parent-template-trigger")]
    [Arguments("template")]
    [Arguments("style-trigger")]
    [Arguments("template-trigger")]
    [Arguments("style")]
    [Arguments("inherited")]
    public async Task FailedSourceCoercionPreservesAcceptedOwnership(string layer)
    {
        var owner = new Owner();
        owner.Assign(layer, Original);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var failure = new InvalidOperationException("Original post-acceptance coercion failure.");
        owner.Coercing = _ => throw failure;
        var errors = new List<Exception>();
        try
        {
            owner.Assign(layer, Candidate);
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }

        var raw = owner.ReadLocalValue(Owner.ValueProperty);
        owner.CoerceValue(Owner.ValueProperty);
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(errors[0], failure)).IsTrue();
        if (layer == "local")
        {
            await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Current);
            await Assert.That(raw).IsEqualTo(Current);
            await Assert.That(owner.CaptureRawSourceValues().Contains(Original)).IsTrue();
            return;
        }

        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Candidate);
        await Assert.That(ReferenceEquals(raw, DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>Exposes real source layers and one-shot callbacks without a separate authority map.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the source under test.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new(0, null, static (owner, value) => ((Owner)owner).Coerce(value)));

        /// <summary>Gets or sets the callback-bearing effective lookup.</summary>
        public Action? Getting { get; set; }

        /// <summary>Gets or sets one-shot coercion reentry.</summary>
        public Func<object?, object?>? Coercing { get; set; }

        /// <summary>Assigns the actual raw layer.</summary>
        /// <param name="layer">The source name.</param>
        /// <param name="value">The source value.</param>
        public void Assign(string layer, int value)
        {
            Action<int> assign = layer switch
            {
                "local" => candidate => SetValue(ValueProperty, candidate),
                "parent-template-trigger" => candidate => SetParentTemplateTriggerValue(ValueProperty, candidate),
                "template" => candidate => SetTemplateValue(ValueProperty, candidate),
                "style-trigger" => candidate => SetStyleTriggerValue(ValueProperty, candidate),
                "template-trigger" => candidate => SetTemplateTriggerValue(ValueProperty, candidate),
                "style" => candidate => SetStyleValue(ValueProperty, candidate),
                "inherited" => candidate => SetInheritedValue(ValueProperty, candidate),
                _ => throw new ArgumentException("Unknown source.", nameof(layer)),
            };
            assign(value);
        }

        /// <summary>Clears the actual accepted source and its modifier.</summary>
        /// <param name="layer">The source name.</param>
        public void Clear(string layer)
        {
            Action clear = layer switch
            {
                "local" => () => ClearValue(ValueProperty),
                "parent-template-trigger" => () => ClearParentTemplateTriggerValue(ValueProperty),
                "template" => () => ClearTemplateValue(ValueProperty),
                "style-trigger" => () => ClearStyleTriggerValue(ValueProperty),
                "template-trigger" => () => ClearTemplateTriggerValue(ValueProperty),
                "style" => () => ClearStyleValue(ValueProperty),
                "inherited" => () => ClearInheritedValue(ValueProperty),
                _ => throw new ArgumentException("Unknown source.", nameof(layer)),
            };
            clear();
        }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var callback = Getting;
            Getting = null;
            callback?.Invoke();
            return base.GetValueCore(dp);
        }

        /// <summary>Runs coercion reentry once.</summary>
        /// <param name="value">The accepted current candidate.</param>
        /// <returns>The prepared candidate.</returns>
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }
}

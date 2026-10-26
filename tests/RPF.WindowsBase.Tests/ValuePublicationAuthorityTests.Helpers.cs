// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides observable application callbacks for publication authority tests.</summary>
public sealed partial class ValuePublicationAuthorityTests
{
    /// <summary>The later nested accepted value.</summary>
    private const int NestedValue = 2;

    /// <summary>The replacement raw or current source.</summary>
    private const int ReplacementValue = 3;

    /// <summary>The unmistakably obsolete candidate returned after nested mutation.</summary>
    private const int StaleValue = 99;

    /// <summary>Identifies an ordinary payload whose comparison can execute application code.</summary>
    private static readonly DependencyProperty PayloadProperty = DependencyProperty.Register("AuthorityPayload", typeof(PayloadValue), typeof(ValuePublicationAuthorityTests));

    /// <summary>Checks externally observed state without inspecting publication implementation fields.</summary>
    /// <param name="condition">Whether the requirement holds.</param>
    /// <param name="message">The failed requirement.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Captures the exact first exception from a synchronous request.</summary>
    /// <param name="action">The actual request.</param>
    /// <returns>The original error, or null.</returns>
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

    /// <summary>Invokes application equality through a genuinely value-typed property.</summary>
    /// <param name="state">The retained application comparison state.</param>
    private readonly struct PayloadValue(Payload? state) : IEquatable<PayloadValue>
    {
        /// <summary>The shared application comparison state.</summary>
        private readonly Payload? _state = state;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is PayloadValue other && Equals(other);

        /// <inheritdoc/>
        public bool Equals(PayloadValue other) => _state is null ? other._state is null : _state.Equals(other._state);

        /// <inheritdoc/>
        public override int GetHashCode() => _state?.GetHashCode() ?? 0;
    }

    /// <summary>Supplies the actual property publication hooks.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the independently validated and coerced test value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "AuthorityValue",
            typeof(int),
            typeof(Owner),
            new(
                0,
                static (owner, change) => ((Owner)owner).Transitions.Add(((int)change.OldValue!, (int)change.NewValue!)),
                static (owner, value) => ((Owner)owner).Coerce(value)),
            static value => value is int integer && integer >= 0);

        /// <summary>Identifies an unrelated property on the same target.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("AuthorityOther", typeof(int), typeof(Owner));

        /// <summary>Gets or sets one-shot owner getter reentry.</summary>
        internal Action? Getting { get; set; }

        /// <summary>Gets or sets one-shot base resolution reentry.</summary>
        internal Action? Resolving { get; set; }

        /// <summary>Gets or sets whether this owner supplies an actual default-style source.</summary>
        internal bool HasDefaultStyle { get; set; }

        /// <summary>Gets or sets one-shot effective evaluation reentry.</summary>
        internal Action? Evaluating { get; set; }

        /// <summary>Gets or sets one-shot public Begin reentry.</summary>
        internal Action? Beginning { get; set; }

        /// <summary>Gets or sets one-shot coercion reentry.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets the actual old/new metadata notification payloads.</summary>
        internal List<(int Old, int New)> Transitions { get; } = [];

        /// <summary>Installs exactly one callback at the requested real boundary.</summary>
        /// <param name="stage">The callback boundary.</param>
        /// <param name="callback">The nested accepted assignment.</param>
        internal void SetCallback(string stage, Action callback)
        {
            if (stage == "coerce")
            {
                Coercing = value =>
                {
                    callback();
                    return value;
                };
            }
            else if (stage == "evaluate")
            {
                Evaluating = callback;
            }
            else if (stage == "resolve")
            {
                HasDefaultStyle = true;
                Resolving = callback;
            }
            else if (stage == "begin")
            {
                Coercing = static _ => StaleValue;
                Beginning = callback;
            }
            else
            {
                throw new ArgumentException("Unknown callback boundary.", nameof(stage));
            }
        }

        /// <summary>Writes an actual source through the existing protected/public API.</summary>
        /// <param name="layer">The source identity.</param>
        /// <param name="value">The accepted raw value.</param>
        internal void Assign(string layer, int value)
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
                _ => throw new ArgumentException("Unknown source layer.", nameof(layer)),
            };
            assign(value);
        }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var value = base.GetValueCore(dp);
            var callback = Getting;
            Getting = null;
            callback?.Invoke();
            return value;
        }

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            var callback = Evaluating;
            Evaluating = null;
            callback?.Invoke();
            return baseValue;
        }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            var callback = Resolving;
            Resolving = null;
            callback?.Invoke();
            value = 0;
            return HasDefaultStyle;
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var callback = Beginning;
            Beginning = null;
            callback?.Invoke();
            return base.BeginPropertyChange(args);
        }

        /// <summary>Runs the next coercer at most once, allowing safe nested publication.</summary>
        /// <param name="value">The candidate.</param>
        /// <returns>The application result.</returns>
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    /// <summary>Uses ordinary object equality, independent of sealed dependency-object identity.</summary>
    private sealed class Payload
    {
        /// <summary>Gets or sets the next application comparison callback.</summary>
        internal Action? Comparing { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            var callback = Comparing;
            Comparing = null;
            callback?.Invoke();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Preserves eager clear semantics when a mutation-access hook admits a previously absent layer.</summary>
[NotInParallel]
public sealed class LazyClearLayerReentryTests
{
    /// <summary>The value assigned to the property targeted by the outer clear.</summary>
    private const int AssignedValue = 23;

    /// <summary>The independent assignment that the outer clear must preserve.</summary>
    private const int OtherValue = 17;

    /// <summary>Identifies the six genuine nonlocal precedence layers.</summary>
    private enum Layer
    {
        /// <summary>The public template attribute layer.</summary>
        Template,

        /// <summary>The protected style setter layer.</summary>
        Style,

        /// <summary>The protected inherited-value layer.</summary>
        Inherited,

        /// <summary>The protected style-trigger layer.</summary>
        StyleTrigger,

        /// <summary>The protected template-trigger layer.</summary>
        TemplateTrigger,

        /// <summary>The protected parent-template-trigger layer.</summary>
        ParentTemplateTrigger,
    }

    /// <summary>A first-use clear removes a reentrant assignment to its property and retains another property in the same layer.</summary>
    /// <returns>The completed synchronous owner-thread assertions.</returns>
    [Test]
    public Task FirstClearSeesLayerCreatedByMutationAccessReentry()
    {
        foreach (var layer in Enum.GetValues<Layer>())
        {
            var owner = new ReentrantOwner();
            owner.NextMutation = () =>
            {
                owner.Assign(layer, ReentrantOwner.ValueProperty, AssignedValue);
                owner.Assign(layer, ReentrantOwner.OtherProperty, OtherValue);
            };
            owner.Clear(layer, ReentrantOwner.ValueProperty);
            Check(Equals(owner.GetValue(ReentrantOwner.ValueProperty), 0), "The outer clear must remove the assignment admitted by its mutation-access hook.");
            Check(Equals(owner.GetValue(ReentrantOwner.OtherProperty), OtherValue), "Clearing one identity must preserve the independent reentrant assignment in that layer.");
            Check(owner.GetLocalValueEnumerator().Count == 0, "Genuine lower-layer reentry must not create local assignments.");
            owner.Clear(layer, ReentrantOwner.OtherProperty);
            Check(Equals(owner.GetValue(ReentrantOwner.OtherProperty), 0), "The retained independent assignment must still be removable through the same real clear API.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks an independently observed public value.</summary>
    /// <param name="condition">Whether the observed contract holds.</param>
    /// <param name="message">The specific violated requirement.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Uses a genuine protected mutation-access extension point and precedence operations.</summary>
    private sealed class ReentrantOwner : DependencyObject
    {
        /// <summary>The actual property targeted by the outer clear.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("ClearReentryValue", typeof(int), typeof(ReentrantOwner), new(0));

        /// <summary>The independent property assigned during the same real hook.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("ClearReentryOther", typeof(int), typeof(ReentrantOwner), new(0));

        /// <summary>Gets or sets the one-shot work invoked after the genuine owner-access check.</summary>
        internal Action? NextMutation { get; set; }

        /// <summary>Assigns one real precedence layer through its public or protected API.</summary>
        /// <param name="layer">The precedence layer.</param>
        /// <param name="property">The property identity.</param>
        /// <param name="value">The assignment.</param>
        internal void Assign(Layer layer, DependencyProperty property, int value)
        {
            Action<DependencyProperty, object?> assign = layer switch
            {
                Layer.Template => SetTemplateValue,
                Layer.Style => SetStyleValue,
                Layer.Inherited => SetInheritedValue,
                Layer.StyleTrigger => SetStyleTriggerValue,
                Layer.TemplateTrigger => SetTemplateTriggerValue,
                Layer.ParentTemplateTrigger => SetParentTemplateTriggerValue,
                _ => throw new ArgumentOutOfRangeException(nameof(layer)),
            };
            assign(property, value);
        }

        /// <summary>Clears one real precedence layer through its public or protected API.</summary>
        /// <param name="layer">The precedence layer.</param>
        /// <param name="property">The property identity.</param>
        internal void Clear(Layer layer, DependencyProperty property)
        {
            Action<DependencyProperty> clear = layer switch
            {
                Layer.Template => ClearTemplateValue,
                Layer.Style => ClearStyleValue,
                Layer.Inherited => ClearInheritedValue,
                Layer.StyleTrigger => ClearStyleTriggerValue,
                Layer.TemplateTrigger => ClearTemplateTriggerValue,
                Layer.ParentTemplateTrigger => ClearParentTemplateTriggerValue,
                _ => throw new ArgumentOutOfRangeException(nameof(layer)),
            };
            clear(property);
        }

        /// <summary>Checks the actual creating thread before performing one-shot reentrant assignments.</summary>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            var reentry = NextMutation;
            NextMutation = null;
            reentry?.Invoke();
        }
    }
}

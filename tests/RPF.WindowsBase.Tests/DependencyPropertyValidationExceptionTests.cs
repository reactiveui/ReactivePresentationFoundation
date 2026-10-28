// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native validator rejection through each public dependency-property write path.</summary>
[NotInParallel]
public sealed class DependencyPropertyValidationExceptionTests
{
    /// <summary>The accepted effective and local value before rejection.</summary>
    private const int AcceptedValue = 3;

    /// <summary>The correctly typed value rejected by the registered validator.</summary>
    private const int RejectedValue = -1;

    /// <summary>Preserves accepted state and the native parameterless validation error.</summary>
    /// <param name="operation">The public write route.</param>
    /// <returns>The asynchronous native validation assertions.</returns>
    [Test]
    [Arguments("SetValue")]
    [Arguments("SetCurrentValue")]
    [Arguments("CLR")]
    public async Task ValidatorRejectionHasNoParameterAndPreservesValue(string operation)
    {
        var target = new ValidationTarget { Value = AcceptedValue };
        ValidationTarget.ResetValidationCalls();
        var failure = await Assert.That(() => Write(target, operation)).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(ValidationTarget.ValidationCalls).IsEqualTo(1);
        await Assert.That(target.Value).IsEqualTo(AcceptedValue);
        await Assert.That(target.ReadLocalValue(ValidationTarget.ValueProperty)).IsEqualTo((object)AcceptedValue);
    }

    /// <summary>Submits the same invalid value through one public write route.</summary>
    /// <param name="target">The independently initialized target.</param>
    /// <param name="operation">The public write route.</param>
    private static void Write(ValidationTarget target, string operation)
    {
        if (operation == "SetValue")
        {
            target.SetValue(ValidationTarget.ValueProperty, RejectedValue);
            return;
        }

        if (operation == "SetCurrentValue")
        {
            target.SetCurrentValue(ValidationTarget.ValueProperty, RejectedValue);
            return;
        }

        target.Value = RejectedValue;
    }

    /// <summary>Registers a validator independently of framework property wrappers.</summary>
    private sealed class ValidationTarget : DependencyObject
    {
        /// <summary>Identifies the independently validated integer property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(ValidationTarget),
            new(0),
            Validate);

        /// <summary>Counts validator calls after initialization.</summary>
        private static int _validationCalls;

        /// <summary>Gets the exact number of submitted validation requests.</summary>
        public static int ValidationCalls => _validationCalls;

        /// <summary>Gets or sets the ordinary CLR wrapper value.</summary>
        public int Value { get => (int)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

        /// <summary>Excludes registration and accepted initialization from each rejection observation.</summary>
        internal static void ResetValidationCalls() => _validationCalls = 0;

        /// <summary>Rejects negative requests without changing target state.</summary>
        /// <param name="value">The correctly typed requested value.</param>
        /// <returns>Whether the requested value is a nonnegative integer.</returns>
        private static bool Validate(object value)
        {
            _validationCalls++;
            return value is int number && number >= 0;
        }
    }
}

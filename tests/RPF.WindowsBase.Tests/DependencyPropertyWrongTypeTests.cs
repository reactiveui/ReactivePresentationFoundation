// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native type rejection before validation or expression retirement.</summary>
[NotInParallel]
public sealed class DependencyPropertyWrongTypeTests
{
    /// <summary>The accepted raw local value.</summary>
    private const int LocalValue = 3;

    /// <summary>The current modifier installed over an existing binding.</summary>
    private const int CurrentValue = 9;

    /// <summary>Gets the wrong-type public write and expression matrix.</summary>
    /// <returns>The write route, value type and local-source configuration.</returns>
    public static IEnumerable<(bool Current, string Kind, bool Bound)> Cases()
    {
        foreach (var current in new[] { false, true })
        {
            foreach (var kind in new[] { "null", "string", "double" })
            {
                yield return (current, kind, false);
                yield return (current, kind, true);
            }
        }
    }

    /// <summary>Rejects wrong types without invoking validators or replacing local expressions/current values.</summary>
    /// <param name="current">Whether to use SetCurrentValue.</param>
    /// <param name="kind">The invalid runtime value type.</param>
    /// <param name="bound">Whether the property retains a binding and current modifier.</param>
    /// <returns>The asynchronous native type-admission assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task WrongTypesPreserveAcceptedState(bool current, string kind, bool bound)
    {
        var target = new ValidatedTarget { Value = LocalValue };
        if (bound)
        {
            _ = BindingOperations.SetBinding(target, ValidatedTarget.ValueProperty, new Binding(nameof(BindingSource.Value))
            {
                Source = new BindingSource(),
                Mode = BindingMode.OneWay,
            });
            target.SetCurrentValue(ValidatedTarget.ValueProperty, CurrentValue);
        }

        var previousLocal = target.ReadLocalValue(ValidatedTarget.ValueProperty);
        var previousBinding = BindingOperations.GetBindingExpression(target, ValidatedTarget.ValueProperty);
        ValidatedTarget.ResetValidationCalls();
        var failure = await Assert.That(() => Write(target, current, InvalidValue(kind))).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(ValidatedTarget.ValidationCalls).IsEqualTo(0);
        await Assert.That(target.Value).IsEqualTo(bound ? CurrentValue : LocalValue);
        await Assert.That(target.ReadLocalValue(ValidatedTarget.ValueProperty)).IsSameReferenceAs(previousLocal);
        await Assert.That(BindingOperations.GetBindingExpression(target, ValidatedTarget.ValueProperty)).IsSameReferenceAs(previousBinding);
    }

    /// <summary>Checks target thread ownership before inspecting invalid requested types.</summary>
    /// <param name="current">Whether to use SetCurrentValue.</param>
    /// <param name="kind">The invalid runtime value type.</param>
    /// <returns>The asynchronous native thread-precedence assertions.</returns>
    [Test]
    [Arguments(false, "null")]
    [Arguments(false, "string")]
    [Arguments(true, "null")]
    [Arguments(true, "string")]
    public async Task ForeignThreadPrecedesWrongTypeValidation(bool current, string kind)
    {
        var target = new ValidatedTarget { Value = LocalValue };
        ValidatedTarget.ResetValidationCalls();
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                Write(target, current, InvalidValue(kind));
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        worker.Start();
        worker.Join();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(ValidatedTarget.ValidationCalls).IsEqualTo(0);
        await Assert.That(target.Value).IsEqualTo(LocalValue);
        await Assert.That(target.ReadLocalValue(ValidatedTarget.ValueProperty)).IsEqualTo((object)LocalValue);
    }

    /// <summary>Creates invalid values whose types cannot satisfy an integer dependency property.</summary>
    /// <param name="kind">The requested invalid runtime type.</param>
    /// <returns>The exact invalid requested value.</returns>
    private static object? InvalidValue(string kind)
    {
        if (kind == "null")
        {
            return null;
        }

        return kind == "string" ? "wrong" : (object)(double)LocalValue;
    }

    /// <summary>Uses public dependency-property writes without an accessor-specific wrapper.</summary>
    /// <param name="target">The owner-thread target.</param>
    /// <param name="current">Whether to retain the current-value source.</param>
    /// <param name="value">The invalid requested value.</param>
    private static void Write(ValidatedTarget target, bool current, object? value)
    {
        if (current)
        {
            target.SetCurrentValue(ValidatedTarget.ValueProperty, value);
            return;
        }

        target.SetValue(ValidatedTarget.ValueProperty, value);
    }

    /// <summary>Provides a stable, ordinary source whose binding must survive rejected writes.</summary>
    private sealed class BindingSource
    {
        /// <summary>Gets the initial bound value.</summary>
        public int Value => LocalValue;
    }

    /// <summary>Counts validation separately from public type admission.</summary>
    private sealed class ValidatedTarget : DependencyObject
    {
        /// <summary>Identifies the correctly typed nonnegative integer property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(ValidatedTarget),
            new(0),
            Validate);

        /// <summary>Counts validation after initialization.</summary>
        private static int _validationCalls;

        /// <summary>Gets the exact validator invocation count.</summary>
        public static int ValidationCalls => _validationCalls;

        /// <summary>Gets or sets the typed wrapper value.</summary>
        public int Value { get => (int)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

        /// <summary>Excludes registration and accepted initialization from each observation.</summary>
        internal static void ResetValidationCalls() => _validationCalls = 0;

        /// <summary>Counts only correctly typed public requests accepted for value validation.</summary>
        /// <param name="value">The proposed integer.</param>
        /// <returns>Whether the value is nonnegative.</returns>
        private static bool Validate(object value)
        {
            _validationCalls++;
            return value is int number && number >= 0;
        }
    }
}

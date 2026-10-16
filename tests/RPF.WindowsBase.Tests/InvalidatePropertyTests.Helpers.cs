// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides real raw sources and callback-bearing metadata for explicit refresh tests.</summary>
public sealed partial class InvalidatePropertyTests
{
    /// <summary>The original accepted raw value.</summary>
    private const int Raw = 40;

    /// <summary>The external coercion ceiling.</summary>
    private const int Constraint = 20;

    /// <summary>The metadata default.</summary>
    private const int Default = 10;

    /// <summary>The constraint below the default.</summary>
    private const int DefaultCeiling = 5;

    /// <summary>The accepted current modifier.</summary>
    private const int Current = 30;

    /// <summary>The independently accepted nested raw value.</summary>
    private const int Nested = 60;

    /// <summary>The value returned only by the enclosing callback.</summary>
    private const int Outer = 25;

    /// <summary>Bounds dedicated-thread observations.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Performs one real nested public operation independently of the enclosing candidate.</summary>
    /// <param name="owner">The actual target.</param>
    /// <param name="path">The requested operation.</param>
    private static void ApplyNested(Owner owner, string path)
    {
        Action action = path switch
        {
            "set" => () => owner.SetValue(Owner.ValueProperty, Nested),
            "current" => () => owner.SetCurrentValue(Owner.ValueProperty, Current),
            "invalidate" => () => owner.InvalidateProperty(Owner.ValueProperty),
            "coerce" => () => owner.CoerceValue(Owner.ValueProperty),
            "rejected" => () => Check(Capture(() => owner.SetValue(Owner.ValueProperty, -1)) is ArgumentException, "The nested invalid source must actually reject."),
            "other-owner" => static () => new Owner().SetValue(Owner.ValueProperty, Nested),
            "other-property" => () => owner.SetValue(Owner.PayloadProperty, new()),
            _ => throw new InvalidOperationException("Unknown scenario."),
        };
        action();
    }

    /// <summary>Captures the exact synchronous failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The actual error, or null.</returns>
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

    /// <summary>Checks an operational requirement.</summary>
    /// <param name="condition">Whether it holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Owns coerced normal/read-only properties without custom publication machinery.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the ordinary accepted raw value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "InvalidateValue",
            typeof(int),
            typeof(Owner),
            new(Default, null, static (owner, value) => ((Owner)owner).Coerce((int)value)),
            static value => value is int number && number >= 0);

        /// <summary>Identifies an independent reference/default-null property.</summary>
        internal static readonly DependencyProperty PayloadProperty = DependencyProperty.Register("InvalidatePayload", typeof(object), typeof(Owner), new(null));

        /// <summary>Authorizes the initial read-only raw write.</summary>
        private static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly(
            "InvalidateReadOnly",
            typeof(int),
            typeof(Owner),
            new(Default, null, static (owner, value) => ((Owner)owner).Coerce((int)value)));

        /// <summary>Gets the read-only property without exposing write authorization.</summary>
        internal static DependencyProperty ReadOnlyProperty => ReadOnlyKey.DependencyProperty;

        /// <summary>Gets or sets the current external constraint.</summary>
        internal int Ceiling { get; set; } = Nested;

        /// <summary>Gets or sets one callback, consumed before invoking application work.</summary>
        internal Func<int, int>? Coercing { get; set; }

        /// <summary>Installs the authorized read-only raw value.</summary>
        /// <param name="value">The accepted value.</param>
        internal void AssignReadOnly(int value) => SetValue(ReadOnlyKey, value);

        /// <summary>Runs a one-shot callback or applies the current external ceiling.</summary>
        /// <param name="value">The preserved base value.</param>
        /// <returns>The candidate effective value.</returns>
        private int Coerce(int value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? Math.Min(value, Ceiling) : callback(value);
        }
    }

    /// <summary>Supplies a real immutable owner for the mutation-access test.</summary>
    private sealed class Child : Freezable
    {
        /// <summary>Identifies the frozen retained value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("InvalidateFrozenValue", typeof(int), typeof(Child), new(Default));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Child();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks accepted-entry capture occurs after successful validation and before metadata coercion.</summary>
[NotInParallel]
public sealed class CurrentCoercion294ValidationTests
{
    /// <summary>The original raw source before validation reentry.</summary>
    private const int Raw = 3;

    /// <summary>The original current modifier.</summary>
    private const int Prior = 7;

    /// <summary>The admitted outer proposal.</summary>
    private const int Outer = 8;

    /// <summary>The value accepted during validation.</summary>
    private const int Nested = 9;

    /// <summary>The nested and outer metadata callback count.</summary>
    private const int NestedCalls = 2;

    /// <summary>Checks each native validation/coercion composition and its later identity refresh.</summary>
    /// <param name="outerCurrent">Whether the outer setter preserves its raw source.</param>
    /// <param name="innerCurrent">Whether validation changes only the current value.</param>
    /// <param name="mode">The outer metadata coercion result.</param>
    /// <param name="effective">The native accepted effective value.</param>
    /// <param name="local">The native public local projection.</param>
    /// <param name="current">The native current ownership.</param>
    /// <param name="refreshed">The effective value after later identity coercion.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, "identity", 8, 8, false, 8)]
    [Arguments(false, false, "unset", 9, 8, false, 8)]
    [Arguments(false, false, "throw", 9, 9, false, 9)]
    [Arguments(false, true, "identity", 8, 8, false, 8)]
    [Arguments(false, true, "unset", 9, 8, false, 8)]
    [Arguments(false, true, "throw", 9, 9, true, 9)]
    [Arguments(true, false, "identity", 8, 8, true, 8)]
    [Arguments(true, false, "unset", 9, 9, false, 9)]
    [Arguments(true, false, "throw", 9, 9, false, 9)]
    [Arguments(true, true, "identity", 8, 8, true, 8)]
    [Arguments(true, true, "unset", 9, 3, false, 3)]
    [Arguments(true, true, "throw", 9, 9, true, 9)]
    public async Task ValidationCaptureMatchesNative(bool outerCurrent, bool innerCurrent, string mode, int effective, int local, bool current, int refreshed)
    {
        var owner = CreateOwner(innerCurrent, mode);
        await WriteOuter(owner, outerCurrent, mode);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(effective);
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(local);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsEqualTo(current);
        await Assert.That(owner.Calls).IsEqualTo(NestedCalls);
        owner.Coercing = null;
        owner.Calls = 0;
        owner.CoerceValue(Owner.ValueProperty);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(refreshed);
        await Assert.That(owner.Calls).IsEqualTo(1);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsEqualTo(current);
    }

    /// <summary>Prepares a one-shot validation mutation with independently selected metadata behavior.</summary>
    /// <param name="innerCurrent">Whether the validator preserves the raw source.</param>
    /// <param name="mode">The metadata callback result.</param>
    /// <returns>The initialized owner.</returns>
    private static Owner CreateOwner(bool innerCurrent, string mode)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.SetCurrentValue(Owner.ValueProperty, Prior);
        owner.Calls = 0;
        Owner.Validating = _ =>
        {
            Owner.Validating = null;
            Write(owner, innerCurrent, Nested);
            return true;
        };
        owner.Coercing = value => (int)value != Outer ? value : mode switch
        {
            "unset" => DependencyProperty.UnsetValue,
            "throw" => throw new InvalidOperationException("Native combined validation/coercion control."),
            _ => value,
        };
        return owner;
    }

    /// <summary>Executes the outer operation and always releases the isolated validation callback.</summary>
    /// <param name="owner">The initialized owner.</param>
    /// <param name="current">Whether the outer setter changes only the current value.</param>
    /// <param name="mode">The native metadata behavior.</param>
    /// <returns>A task representing the asynchronous exception assertion.</returns>
    private static async Task WriteOuter(Owner owner, bool current, string mode)
    {
        try
        {
            if (mode == "throw")
            {
                await Assert.That(() => Write(owner, current, Outer)).Throws<InvalidOperationException>();
            }
            else
            {
                Write(owner, current, Outer);
            }
        }
        finally
        {
            Owner.Validating = null;
        }
    }

    /// <summary>Invokes the selected setter without emulating source state.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="current">Whether to preserve its raw assignment.</param>
    /// <param name="value">The proposal.</param>
    private static void Write(Owner owner, bool current, int value)
    {
        if (current)
        {
            owner.SetCurrentValue(Owner.ValueProperty, value);
        }
        else
        {
            owner.SetValue(Owner.ValueProperty, value);
        }
    }

    /// <summary>Provides independently observable validation and metadata callback stages.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The validated and coerced integer property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(Owner),
            new(0, null, static (owner, value) =>
            {
                var target = (Owner)owner;
                target.Calls++;
                return target.Coercing?.Invoke(value) ?? value;
            }),
            static value => Validating?.Invoke(value) ?? true);

        /// <summary>Gets or sets the isolated validation callback.</summary>
        internal static Func<object, bool>? Validating { get; set; }

        /// <summary>Gets or sets the metadata callback.</summary>
        internal Func<object, object>? Coercing { get; set; }

        /// <summary>Gets or sets the metadata callback count.</summary>
        internal int Calls { get; set; }
    }
}

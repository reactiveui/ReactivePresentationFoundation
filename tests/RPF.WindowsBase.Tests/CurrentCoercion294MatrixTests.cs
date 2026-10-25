// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks all 64 independently captured native current-value matrix observations.</summary>
public sealed class CurrentCoercion294MatrixTests
{
    /// <summary>The initial local value or accepted current proposal.</summary>
    private const int ExistingLocalValue = 7;

    /// <summary>The original raw assignment beneath the initial current modifier.</summary>
    private const int ExistingCurrentLocalValue = 3;

    /// <summary>The number of callbacks native invokes for each explicit operation.</summary>
    private const int OneCoercionCall = 1;

    /// <summary>Checks accepted current/coercion composition and subsequent identity recoercion.</summary>
    /// <param name="state">The initial raw and current source state.</param>
    /// <param name="transform">Whether the proposal is distinctly coerced.</param>
    /// <param name="input">The current-value proposal.</param>
    /// <param name="effective">The accepted effective value.</param>
    /// <param name="current">The native current modifier flag.</param>
    /// <param name="local">The projected local value.</param>
    /// <param name="recoercion">The effective value and current flag after identity recoercion.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("default", false, 0, 0, false, "UNSET", "0|false")]
    [Arguments("default", false, 3, 3, true, "3", "3|true")]
    [Arguments("default", false, 7, 7, true, "7", "7|true")]
    [Arguments("default", false, 8, 8, true, "8", "8|true")]
    [Arguments("default", true, 0, 1, false, "UNSET", "0|false")]
    [Arguments("default", true, 3, 4, false, "UNSET", "0|false")]
    [Arguments("default", true, 7, 8, false, "UNSET", "0|false")]
    [Arguments("default", true, 8, 9, false, "UNSET", "0|false")]
    [Arguments("local", false, 0, 0, true, "0", "0|true")]
    [Arguments("local", false, 3, 3, true, "3", "3|true")]
    [Arguments("local", false, 7, 7, false, "7", "7|false")]
    [Arguments("local", false, 8, 8, true, "8", "8|true")]
    [Arguments("local", true, 0, 1, false, "7", "7|false")]
    [Arguments("local", true, 3, 4, false, "7", "7|false")]
    [Arguments("local", true, 7, 8, false, "7", "7|false")]
    [Arguments("local", true, 8, 9, false, "7", "7|false")]
    [Arguments("default-current", false, 0, 0, false, "UNSET", "0|false")]
    [Arguments("default-current", false, 3, 3, true, "3", "3|true")]
    [Arguments("default-current", false, 7, 7, true, "7", "7|true")]
    [Arguments("default-current", false, 8, 8, true, "8", "8|true")]
    [Arguments("default-current", true, 0, 1, false, "UNSET", "0|false")]
    [Arguments("default-current", true, 3, 4, false, "UNSET", "0|false")]
    [Arguments("default-current", true, 7, 8, false, "UNSET", "0|false")]
    [Arguments("default-current", true, 8, 9, false, "UNSET", "0|false")]
    [Arguments("local-current", false, 0, 0, true, "0", "0|true")]
    [Arguments("local-current", false, 3, 3, false, "3", "3|false")]
    [Arguments("local-current", false, 7, 7, true, "7", "7|true")]
    [Arguments("local-current", false, 8, 8, true, "8", "8|true")]
    [Arguments("local-current", true, 0, 1, false, "3", "3|false")]
    [Arguments("local-current", true, 3, 4, false, "3", "3|false")]
    [Arguments("local-current", true, 7, 8, false, "3", "3|false")]
    [Arguments("local-current", true, 8, 9, false, "3", "3|false")]
    public async Task CurrentValueAndRecoercionMatchNativeMatrix(string state, bool transform, int input, int effective, bool current, string local, string recoercion)
    {
        var owner = CreateOwner(state);
        owner.Calls = 0;
        owner.Transform = transform;
        owner.SetCurrentValue(Owner.ValueProperty, input);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(effective);
        await Assert.That(owner.Calls).IsEqualTo(OneCoercionCall);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsEqualTo(current);
        var projected = owner.ReadLocalValue(Owner.ValueProperty);
        await Assert.That(ReferenceEquals(projected, DependencyProperty.UnsetValue) ? "UNSET" : projected?.ToString()).IsEqualTo(local);
        owner.Transform = false;
        owner.Calls = 0;
        owner.CoerceValue(Owner.ValueProperty);
        await AssertRecoercion(owner, recoercion);
    }

    /// <summary>Creates and materializes the exact initial raw/current composition.</summary>
    /// <param name="state">The independently calibrated source state.</param>
    /// <returns>The prepared owner.</returns>
    private static Owner CreateOwner(string state)
    {
        var owner = new Owner();
        if (state is "local" or "local-current")
        {
            owner.SetValue(Owner.ValueProperty, state == "local" ? ExistingLocalValue : ExistingCurrentLocalValue);
        }

        if (state.EndsWith("-current", StringComparison.Ordinal))
        {
            owner.SetCurrentValue(Owner.ValueProperty, ExistingLocalValue);
        }

        _ = owner.GetValue(Owner.ValueProperty);
        return owner;
    }

    /// <summary>Checks the effective value and ownership after explicit identity recoercion.</summary>
    /// <param name="owner">The coerced owner.</param>
    /// <param name="expected">The native effective value and current flag.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertRecoercion(Owner owner, string expected)
    {
        var values = expected.Split('|');
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(int.Parse(values[0], System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(owner.Calls).IsEqualTo(OneCoercionCall);
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsEqualTo(bool.Parse(values[1]));
    }

    /// <summary>Provides counted native metadata coercion.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The integer property under test.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(Owner), new(0, null, static (dependencyObject, value) =>
        {
            var owner = (Owner)dependencyObject;
            owner.Calls++;
            return owner.Transform ? (int)value + 1 : value;
        }));

        /// <summary>Gets or sets the coercion count.</summary>
        internal int Calls { get; set; }

        /// <summary>Gets or sets whether coercion returns a distinct value.</summary>
        internal bool Transform { get; set; }
    }
}

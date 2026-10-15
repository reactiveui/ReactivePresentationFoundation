// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace StyleSetterCompatibilityFixture;

/// <summary>Requires genuine Microsoft setter hierarchy, collection and lifecycle signatures.</summary>
public static class Entry
{
    /// <summary>The ordinary style width.</summary>
    private const double OrdinaryWidth = 42;

    /// <summary>The active trigger width.</summary>
    private const double TriggerWidth = 84;

    /// <summary>The matching trigger height.</summary>
    private const double TriggerHeight = 24;

    /// <summary>The successful fixture completion marker.</summary>
    private const int Success = 43;

    /// <summary>The tolerance for observed dependency-property numeric values.</summary>
    private const double Tolerance = 0.000001;

    /// <summary>Returns the marker only after inherited, triggered and sealed operations succeed.</summary>
    /// <returns>The completion marker.</returns>
    public static int Probe()
    {
        var setter = new Setter(FrameworkElement.WidthProperty, OrdinaryWidth, null);
        SetterBase definition = setter;
        var inherited = new Style(typeof(Border));
        SetterBaseCollection entries = inherited.Setters;
        entries.Add(definition);
        var style = new Style(typeof(Border), inherited);
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = TriggerHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerWidth));
        style.Triggers.Add(trigger);
        var border = new Border { Style = style };
        Require(IsExpected(border.Width, OrdinaryWidth) && style.IsSealed && inherited.IsSealed && entries.IsSealed && definition.IsSealed);
        border.Height = TriggerHeight;
        Require(IsExpected(border.Width, TriggerWidth));
        border.Height = 0D;
        Require(IsExpected(border.Width, OrdinaryWidth));
        var rejected = false;
        try
        {
            setter.Value = 1D;
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        Require(rejected);
        border.Style = null;
        Require(double.IsNaN(border.Width));
        return Success;
    }

    /// <summary>Compares observed values with the declared numeric expectation.</summary>
    /// <param name="actual">The observed effective value.</param>
    /// <param name="expected">The expected declared value.</param>
    /// <returns>Whether the observed value meets the expectation.</returns>
    private static bool IsExpected(double actual, double expected) => Math.Abs(actual - expected) < Tolerance;

    /// <summary>Rejects a fixture whose actual operations have diverged.</summary>
    /// <param name="condition">The required operation result.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("The actual setter compatibility operation failed.");
    }
}

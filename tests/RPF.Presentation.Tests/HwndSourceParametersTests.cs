// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

#pragma warning disable PSH1000, RCS1208, SST1107, SST1172, SST1305, SST1426, SST1442, SST1471, SST1611, SST1615, SST2202

/// <summary>Verifies the portable HwndSource creation-parameter value contract.</summary>
public sealed class HwndSourceParametersTests
{
    /// <summary>Defines the standard style used by the name-only constructor.</summary>
    private const int DefaultWindowStyle = 0x12CF0000;

    /// <summary>Defines the Win32 child-window style bit.</summary>
    private const int ChildWindowStyle = 0x40000000;

    /// <summary>Defines the Win32 clip-children style bit.</summary>
    private const int ClipChildrenWindowStyle = 0x02000000;

    /// <summary>Checks the zero value and name-only constructor defaults.</summary>
    [Test]
    public void ConstructorsExposeCanonicalDefaults()
    {
        var zero = default(HwndSourceParameters);
        Require(zero.WindowClassStyle == 0 && zero.WindowStyle == 0 && zero.ExtendedWindowStyle == 0, "The zero value must preserve zero style fields.");
        Require(zero.PositionX == 0 && zero.PositionY == 0 && zero.Width == 0 && zero.Height == 0, "The zero value must preserve zero geometry.");
        Require(zero.WindowName is null && zero.ParentWindow == IntPtr.Zero && zero.HwndSourceHook is null, "The zero value must preserve null reference and handle fields.");
        Require(!zero.HasAssignedSize && !zero.AdjustSizingForNonClientArea && !zero.TreatAncestorsAsNonClientArea, "The zero value must preserve false sizing flags.");
        Require(!zero.UsesPerPixelOpacity && !zero.UsesPerPixelTransparency, "The zero value must preserve false transparency flags.");
        Require(zero.RestoreFocusMode == RestoreFocusMode.Auto && zero.AcquireHwndFocusInMenuMode && zero.TreatAsInputRoot, "The zero value must expose the canonical effective defaults.");

        var named = new HwndSourceParameters("name");
        Require(named.WindowName == "name" && named.WindowStyle == DefaultWindowStyle, "The name-only constructor must store its name and standard style.");
        Require(named.Width == 1 && named.Height == 1 && !named.HasAssignedSize, "The name-only constructor must use the unassigned one-pixel surface default.");
        Require(named.PositionX == int.MinValue && named.PositionY == int.MinValue, "The name-only constructor must request default Win32 placement.");

        var nullNamed = new HwndSourceParameters(null!);
        Require(nullNamed.WindowName is null, "The name-only constructor must accept and preserve null.");
    }

    /// <summary>Checks size assignment, position mutation and unrestricted integer values.</summary>
    [Test]
    public void GeometryAndStyleMutatorsPreserveAssignedValues()
    {
        var value = new HwndSourceParameters("sized", -1, int.MaxValue);
        Require(value.Width == -1 && value.Height == int.MaxValue && value.HasAssignedSize, "The size constructor must accept arbitrary integers and mark the size assigned.");
        value.SetPosition(int.MinValue, int.MaxValue);
        Require(value.PositionX == int.MinValue && value.PositionY == int.MaxValue, "SetPosition must preserve arbitrary integers.");
        value.PositionX = 17;
        value.PositionY = 19;
        value.SetSize(-23, 29);
        Require(value.PositionX == 17 && value.PositionY == 19 && value.Width == -23 && value.Height == 29, "Position and size mutators must preserve their values.");

        value.WindowClassStyle = -31;
        value.WindowStyle = ChildWindowStyle;
        value.ExtendedWindowStyle = -37;
        Require(
            value.WindowClassStyle == -31 && value.WindowStyle == (ChildWindowStyle | ClipChildrenWindowStyle) && value.ExtendedWindowStyle == -37,
            "Style setters must preserve their documented bit behavior.");
    }

    /// <summary>Checks all passive settings and the generated message-hook delegate contract.</summary>
    [Test]
    public void PassiveSettingsAndHookRoundTrip()
    {
        var value = default(HwndSourceParameters);
        value.WindowName = "changed";
        value.ParentWindow = new IntPtr(-41);
        value.AdjustSizingForNonClientArea = true;
        value.TreatAncestorsAsNonClientArea = true;
        value.UsesPerPixelOpacity = true;
        value.UsesPerPixelTransparency = true;
        value.RestoreFocusMode = RestoreFocusMode.None;
        value.AcquireHwndFocusInMenuMode = false;
        value.HwndSourceHook = Hook;
        var handled = false;
        var result = value.HwndSourceHook(new IntPtr(2), 3, new IntPtr(5), new IntPtr(7), ref handled);

        Require(value.WindowName == "changed" && value.ParentWindow == new IntPtr(-41), "Name and parent setters must round trip.");
        Require(value.AdjustSizingForNonClientArea && value.TreatAncestorsAsNonClientArea, "Non-client area flags must round trip.");
        Require(value.UsesPerPixelOpacity && value.UsesPerPixelTransparency, "Transparency flags must round trip.");
        Require(value.RestoreFocusMode == RestoreFocusMode.None && !value.AcquireHwndFocusInMenuMode, "Focus settings must round trip.");
        Require(result == new IntPtr(17) && handled, "The hook must preserve its return and by-reference handled result.");
    }

    /// <summary>Checks the style-derived input-root default and explicit override.</summary>
    [Test]
    public void TreatAsInputRootTracksStyleUntilExplicitlyAssigned()
    {
        var value = default(HwndSourceParameters);
        Require(value.TreatAsInputRoot, "A zero-style value must default to an input root.");
        value.WindowStyle = ChildWindowStyle;
        Require(!value.TreatAsInputRoot, "A child-style value must default away from an input root.");
        value.TreatAsInputRoot = true;
        value.WindowStyle = ChildWindowStyle;
        Require(value.TreatAsInputRoot, "An explicit input-root assignment must override later style changes.");
    }

    /// <summary>Checks exact equality membership, operators, hash stability and object validation behavior.</summary>
    [Test]
    public void EqualityMatchesCanonicalFieldMembership()
    {
        var baseline = CreatePopulated();
        var identical = baseline;
        Require(baseline.Equals(identical) && baseline == identical && !(baseline != identical), "Exact copies must compare equal through every equality surface.");
        Require(baseline.Equals((object)identical) && baseline.GetHashCode() == identical.GetHashCode(), "Object equality and hash codes must agree for exact copies.");
        Require(!baseline.Equals(null), "Object equality must reject null.");
        RequireThrows<InvalidCastException>(() => baseline.Equals("wrong type"));

        AssertUnequal(baseline, value => { value.WindowClassStyle++; return value; });
        AssertUnequal(baseline, value => { value.WindowStyle++; return value; });
        AssertUnequal(baseline, value => { value.ExtendedWindowStyle++; return value; });
        AssertUnequal(baseline, value => { value.PositionX++; return value; });
        AssertUnequal(baseline, value => { value.PositionY++; return value; });
        AssertUnequal(baseline, value => { value.Width++; return value; });
        AssertUnequal(baseline, value => { value.Height++; return value; });
        AssertUnequal(baseline, value => { value.WindowName = "other"; return value; });
        AssertUnequal(baseline, value => { value.ParentWindow = new IntPtr(101); return value; });
        AssertUnequal(baseline, value => { value.HwndSourceHook = OtherHook; return value; });
        AssertUnequal(baseline, value => { value.AdjustSizingForNonClientArea = false; return value; });
        AssertUnequal(baseline, value => { value.UsesPerPixelOpacity = false; return value; });
        AssertUnequal(baseline, value => { value.UsesPerPixelTransparency = false; return value; });

        var assignmentOnly = default(HwndSourceParameters);
        var explicitlySized = assignmentOnly;
        explicitlySized.Width = 0;
        Require(assignmentOnly != explicitlySized, "Explicit size assignment must participate in equality even when the integer value is unchanged.");

        var ignored = baseline;
        ignored.TreatAsInputRoot = !baseline.TreatAsInputRoot;
        ignored.TreatAncestorsAsNonClientArea = !baseline.TreatAncestorsAsNonClientArea;
        ignored.RestoreFocusMode = RestoreFocusMode.Auto;
        ignored.AcquireHwndFocusInMenuMode = !baseline.AcquireHwndFocusInMenuMode;
        Require(baseline == ignored, "The four later compatibility settings must remain excluded from canonical equality.");
    }

    /// <summary>Creates a value with every equality-participating field populated.</summary>
    /// <returns>The populated value.</returns>
    private static HwndSourceParameters CreatePopulated()
    {
        var value = new HwndSourceParameters("value", 43, 47)
        {
            WindowClassStyle = 53,
            WindowStyle = 59,
            ExtendedWindowStyle = 61,
            ParentWindow = new IntPtr(67),
            HwndSourceHook = Hook,
            AdjustSizingForNonClientArea = true,
            TreatAncestorsAsNonClientArea = true,
            UsesPerPixelOpacity = true,
            UsesPerPixelTransparency = true,
            RestoreFocusMode = RestoreFocusMode.None,
            AcquireHwndFocusInMenuMode = false,
            TreatAsInputRoot = true,
        };
        value.SetPosition(71, 73);
        return value;
    }

    /// <summary>Asserts that mutating one included field makes a copy unequal.</summary>
    /// <param name="baseline">The original value.</param>
    /// <param name="mutation">The copy mutation.</param>
    private static void AssertUnequal(HwndSourceParameters baseline, Func<HwndSourceParameters, HwndSourceParameters> mutation)
    {
        var changed = mutation(baseline);
        Require(!baseline.Equals(changed) && baseline != changed && !(baseline == changed), "Each canonical field must participate in equality.");
    }

    /// <summary>Returns a deterministic value and marks the message handled.</summary>
    private static IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        handled = true;
        return hwnd + msg + wParam + lParam;
    }

    /// <summary>Provides a distinct delegate identity for equality checks.</summary>
    private static IntPtr OtherHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) => IntPtr.Zero;

    /// <summary>Throws a descriptive test failure when a required condition is false.</summary>
    /// <param name="condition">The required condition.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Checks that an action throws the required exception type.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The action to invoke.</param>
    private static void RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"The action must throw {typeof(TException).Name}.");
    }
}

#pragma warning restore PSH1000, RCS1208, SST1107, SST1172, SST1305, SST1426, SST1442, SST1471, SST1611, SST1615, SST2202

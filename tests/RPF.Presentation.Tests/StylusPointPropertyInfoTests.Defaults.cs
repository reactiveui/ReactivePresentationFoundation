// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks all known metric defaults and genuine shared unknown-property fallbacks.</summary>
public sealed partial class StylusPointPropertyInfoTests
{
    /// <summary>Expected metric rows independently transcribed from pinned WPF defaults.</summary>
    private static readonly (string Name, StylusPointProperty Property, int Minimum, int Maximum, StylusPointPropertyUnit Unit, float Resolution)[] Known =
    [
        ("X", StylusPointProperties.X, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000),
        ("Y", StylusPointProperties.Y, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000),
        ("Z", StylusPointProperties.Z, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000),
        ("Width", StylusPointProperties.Width, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000),
        ("Height", StylusPointProperties.Height, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000),
        ("SystemTouch", StylusPointProperties.SystemTouch, 0, 1, StylusPointPropertyUnit.None, 1),
        ("PacketStatus", StylusPointProperties.PacketStatus, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1),
        ("SerialNumber", StylusPointProperties.SerialNumber, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1),
        ("NormalPressure", StylusPointProperties.NormalPressure, 0, 1023, StylusPointPropertyUnit.None, 1),
        ("TangentPressure", StylusPointProperties.TangentPressure, 0, 1023, StylusPointPropertyUnit.None, 1),
        ("ButtonPressure", StylusPointProperties.ButtonPressure, 0, 1023, StylusPointPropertyUnit.None, 1),
        ("XTiltOrientation", StylusPointProperties.XTiltOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10),
        ("YTiltOrientation", StylusPointProperties.YTiltOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10),
        ("AzimuthOrientation", StylusPointProperties.AzimuthOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10),
        ("AltitudeOrientation", StylusPointProperties.AltitudeOrientation, -900, 900, StylusPointPropertyUnit.Degrees, 10),
        ("TwistOrientation", StylusPointProperties.TwistOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10),
        ("PitchRotation", StylusPointProperties.PitchRotation, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1),
        ("RollRotation", StylusPointProperties.RollRotation, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1),
        ("YawRotation", StylusPointProperties.YawRotation, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1),
        ("TipButton", StylusPointProperties.TipButton, 0, 1, StylusPointPropertyUnit.None, 1),
        ("BarrelButton", StylusPointProperties.BarrelButton, 0, 1, StylusPointPropertyUnit.None, 1),
        ("SecondaryTipButton", StylusPointProperties.SecondaryTipButton, 0, 1, StylusPointPropertyUnit.None, 1),
    ];

    /// <summary>Gets the genuine internal defaults type for behavioral calls without adding a friend API.</summary>
    private static Type Defaults => typeof(StylusPointPropertyInfo).Assembly.GetType("System.Windows.Input.StylusPointPropertyInfoDefaults", throwOnError: true)!;

    /// <summary>Every known identifier selects the exact shared field, even from a separate property instance.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task KnownDefaultsRetainMetricsAndSharedIdentity()
    {
        const int customizedMinimum = -42;
        const int customizedMaximum = 42;
        const float customizedResolution = 2;

        foreach (var item in Known)
        {
            var property = new StylusPointProperty(item.Property.Id, item.Property.IsButton);
            var shared = GetDefault(property);
            await Assert.That(shared).IsSameReferenceAs(GetDefault(item.Property));
            Check(ReferenceEquals(shared, Defaults.GetField(item.Name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)), item.Name);
            Check(shared.Id == property.Id && shared.IsButton == property.IsButton, item.Name);
            CheckMetrics(shared, item.Minimum, item.Maximum, item.Unit, item.Resolution);
            var info = new StylusPointPropertyInfo(property);
            Check(!ReferenceEquals(shared, info), "Constructor creates independent metadata");
            Check(info.Id == property.Id && info.IsButton == property.IsButton, item.Name);
            CheckMetrics(info, item.Minimum, item.Maximum, item.Unit, item.Resolution);
            var customized = new StylusPointPropertyInfo(property, customizedMinimum, customizedMaximum, StylusPointPropertyUnit.Seconds, customizedResolution);
            var reset = new StylusPointPropertyInfo(customized);
            CheckMetrics(reset, item.Minimum, item.Maximum, item.Unit, item.Resolution);
        }
    }

    /// <summary>Unknown identities share fallback objects by button classification while new info retains the caller identity.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task UnknownDefaultsPreserveFallbackIdentityAndCallerIdentity()
    {
        const int customizedMinimum = -42;
        const int customizedMaximum = 42;
        const float customizedResolution = 7;

        foreach (var button in new[] { false, true })
        {
            var expected = (StylusPointPropertyInfo)Defaults.GetField(button ? "DefaultButton" : "DefaultValue", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            await Assert.That(expected.IsButton).IsEqualTo(button);
            Check(expected.Id != Guid.Empty, "Genuine random fallback identity");
            Check(ReferenceEquals(expected, GetDefault(expected)), "Fallback object maps to itself");
            foreach (var id in new[] { Guid.Empty, Guid.Parse("01234567-89ab-cdef-0123-456789abcdef") })
            {
                var source = new StylusPointPropertyInfo(new StylusPointProperty(id, button), customizedMinimum, customizedMaximum, StylusPointPropertyUnit.Pounds, customizedResolution);
                Check(ReferenceEquals(expected, GetDefault(source)), "Unknown lookup uses shared fallback");
                var info = new StylusPointPropertyInfo(source);
                Check(info.Id == id && info.IsButton == button, "Caller identity retained");
                Check(!ReferenceEquals(info, expected), "Fallback metrics copied into new object");
                CheckMetrics(info, button ? 0 : int.MinValue, button ? 1 : int.MaxValue, StylusPointPropertyUnit.None, 1);
            }
        }

        Check(!ReferenceEquals(GetDefault(new(Guid.Empty, true)), GetDefault(new(Guid.Empty, false))), "Distinct fallback objects");
    }

    /// <summary>The genuine internal lookup dereferences null; public constructors instead reject null through the base class.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task InternalDefaultLookupRetainsItsNullBehavior()
    {
        var exception = Capture<TargetInvocationException>(static () => _ = GetDefault(null!));
        await Assert.That(exception.InnerException?.GetType()).IsEqualTo(typeof(NullReferenceException));
    }

    /// <summary>Calls the real internal default lookup to observe shared object behavior.</summary>
    /// <param name="property">The lookup property.</param>
    /// <returns>The shared default object.</returns>
    private static StylusPointPropertyInfo GetDefault(StylusPointProperty property) =>
        (StylusPointPropertyInfo)Defaults.GetMethod("GetStylusPointPropertyInfoDefault", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [property])!;
}

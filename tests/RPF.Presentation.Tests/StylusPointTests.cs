// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF stylus point value contract and behavior.</summary>
[NotInParallel]
[SuppressMessage("Performance", "PSH1000", Justification = "Focused parity lambdas retain their nearby test vectors and captured mutable value.")]
[SuppressMessage("Performance", "PSH1100", Justification = "Bounded reflection and sequence checks are not production hot paths.")]
[SuppressMessage("Maintainability", "RCS1208", Justification = "Small assertion helpers favor the direct failure branch.")]
[SuppressMessage("Style", "SST1172", Justification = "The assertion intentionally exercises both equality operators independently.")]
[SuppressMessage("Style", "SST1471", Justification = "Numeric literals are canonical WPF contract vectors and metadata counts.")]
[SuppressMessage("Reliability", "SST1473", Justification = "Exact floating-point behavior, including NaN, is the contract under test.")]
[SuppressMessage("Style", "SST1486", Justification = "Repeated parameter names are pinned exception-contract expectations.")]
[SuppressMessage("Documentation", "SST1611", Justification = "Private focused-test helper parameters are self-describing.")]
[SuppressMessage("Documentation", "SST1615", Justification = "Private focused-test helper return values are self-evident from their signatures.")]
[SuppressMessage("Documentation", "SST1618", Justification = "The private exception-capture type parameter is self-describing.")]
[SuppressMessage("Style", "SST2202", Justification = "Explicit construction types keep parity fixtures readable.")]
public sealed class StylusPointTests
{
    /// <summary>Checks construction, coordinate clamping, pressure validation, and lazy description creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructionCoordinatesAndPressureMatchWpf()
    {
        var empty = default(StylusPoint);
        Check(empty.X == 0.0 && empty.Y == 0.0 && empty.PressureFactor == 0.0F, "Default value");
        Check(empty.Description.PropertyCount == 3 && ReferenceEquals(empty.Description, empty.Description), "Lazy description");
        var ordinary = new StylusPoint(12.5, -4.25);
        await Assert.That(ordinary.PressureFactor).IsEqualTo(0.5F);
        Check(ordinary.X == 12.5 && ordinary.Y == -4.25, "Two-argument coordinates");
        Check(new StylusPoint(double.PositiveInfinity, double.NegativeInfinity).X == StylusPoint.MaxXY, "Positive clamp");
        Check(new StylusPoint(double.PositiveInfinity, double.NegativeInfinity).Y == StylusPoint.MinXY, "Negative clamp");
        Check(Capture<ArgumentOutOfRangeException>(() => _ = new StylusPoint(double.NaN, 0)).ParamName == "x", "NaN x constructor");
        Check(Capture<ArgumentOutOfRangeException>(() => _ = new StylusPoint(0, double.NaN)).ParamName == "y", "NaN y constructor");
        Check(Capture<ArgumentOutOfRangeException>(() => _ = new StylusPoint(0, 0, -0.01F)).ParamName == "pressureFactor", "Low pressure");
        Check(Capture<ArgumentOutOfRangeException>(() => _ = new StylusPoint(0, 0, 1.01F)).ParamName == "pressureFactor", "High pressure");
        Check(float.IsNaN(new StylusPoint(0, 0, float.NaN).PressureFactor), "NaN pressure constructor");

        ordinary.X = double.PositiveInfinity;
        ordinary.Y = double.NegativeInfinity;
        Check(ordinary.X == StylusPoint.MaxXY && ordinary.Y == StylusPoint.MinXY, "Setter clamps");
        Check(Capture<ArgumentOutOfRangeException>(() => ordinary.X = double.NaN).ParamName == "X", "NaN X setter");
        Check(Capture<ArgumentOutOfRangeException>(() => ordinary.Y = double.NaN).ParamName == "Y", "NaN Y setter");
        ordinary.PressureFactor = 0.25F;
        Check(ordinary.PressureFactor == 0.25F, "Pressure setter");
        ordinary.PressureFactor = float.NaN;
        Check(float.IsNaN(ordinary.PressureFactor), "NaN pressure setter");
        Check(Capture<ArgumentOutOfRangeException>(() => ordinary.PressureFactor = -1).ParamName == "PressureFactor", "Low pressure setter");
        Check(Capture<ArgumentOutOfRangeException>(() => ordinary.PressureFactor = 2).ParamName == "PressureFactor", "High pressure setter");

        var below = Internal(0, 0, -2, null, null, false, false);
        var above = Internal(0, 0, 2, null, null, false, false);
        Check(below.PressureFactor == 0 && above.PressureFactor == 1, "Internal pressure clamps");
    }

    /// <summary>Checks verbose construction, additional values, packed buttons, and validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdditionalValuesAndButtonsMatchWpf()
    {
        var basic = new StylusPointDescription();
        var basicPoint = new StylusPoint(1, 2, 0.5F, basic, null!);
        await Assert.That(ReferenceEquals(basicPoint.Description, basic)).IsTrue();
        Check(Capture<ArgumentNullException>(() => _ = new StylusPoint(0, 0, 0.5F, null!, null!)).ParamName == "stylusPointDescription", "Null description");

        var valueProperty = new StylusPointProperty(GuidFrom(1), false);
        var description = Description(valueProperty, StylusPointProperties.TipButton, StylusPointProperties.BarrelButton);
        Check(Capture<ArgumentNullException>(() => _ = new StylusPoint(0, 0, 0.5F, description, null!)).ParamName == "additionalValues", "Null additional values");
        Check(Capture<ArgumentException>(() => _ = new StylusPoint(0, 0, 0.5F, description, [1])).ParamName == "additionalValues", "Short additional values");
        Check(Capture<ArgumentException>(() => _ = new StylusPoint(0, 0, 0.5F, description, [1, 0, 1, 2])).ParamName == "additionalValues", "Long additional values");
        Check(Capture<ArgumentOutOfRangeException>(() => _ = new StylusPoint(0, 0, 0.5F, description, [1, -1, 0])).ParamName == "value", "Invalid constructor button");

        var point = new StylusPoint(3.75, -5.5, 0.25F, description, [17, 1, 0]);
        Check(point.GetPropertyValue(valueProperty) == 17, "Additional value");
        Check(point.GetPropertyValue(StylusPointProperties.TipButton) == 1, "Set first button");
        Check(point.GetPropertyValue(StylusPointProperties.BarrelButton) == 0, "Clear second button");
        Check(point.HasProperty(valueProperty) && !point.HasProperty(StylusPointProperties.Z), "Property query");
        Check(Capture<ArgumentNullException>(() => point.HasProperty(null!)).ParamName == "stylusPointProperty", "Has null");
        Check(Capture<ArgumentNullException>(() => point.GetPropertyValue(null!)).ParamName == "stylusPointProperty", "Get null");
        Check(Capture<ArgumentException>(() => point.GetPropertyValue(StylusPointProperties.Z)).ParamName == "stylusPointProperty", "Get missing");
        Check(point.GetPropertyValue(StylusPointProperties.X) == 3, "Integer X");
        Check(point.GetPropertyValue(StylusPointProperties.Y) == -5, "Integer Y");
        Check(point.GetPropertyValue(StylusPointProperties.NormalPressure) == 255, "Integer pressure");
    }

    /// <summary>Checks property mutation, pressure metrics, and additional-data copy-on-write.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyMutationUsesCanonicalCopyOnWrite()
    {
        var valueProperty = new StylusPointProperty(GuidFrom(2), false);
        var description = Description(valueProperty, StylusPointProperties.TipButton);
        var original = new StylusPoint(1, 2, 0.5F, description, [10, 0]);
        var copy = original;
        copy.SetPropertyValue(valueProperty, 99);
        copy.SetPropertyValue(StylusPointProperties.TipButton, 1);
        Check(original.GetPropertyValue(valueProperty) == 10 && original.GetPropertyValue(StylusPointProperties.TipButton) == 0, "Original unchanged");
        Check(copy.GetPropertyValue(valueProperty) == 99 && copy.GetPropertyValue(StylusPointProperties.TipButton) == 1, "Copy changed");
        copy.SetPropertyValue(StylusPointProperties.TipButton, 0);
        Check(copy.GetPropertyValue(StylusPointProperties.TipButton) == 0, "Button cleared");
        Check(Capture<ArgumentOutOfRangeException>(() => copy.SetPropertyValue(StylusPointProperties.TipButton, -1)).ParamName == "value", "Low button");
        Check(Capture<ArgumentOutOfRangeException>(() => copy.SetPropertyValue(StylusPointProperties.TipButton, 2)).ParamName == "value", "High button");
        Check(Capture<ArgumentNullException>(() => copy.SetPropertyValue(null!, 0)).ParamName == "stylusPointProperty", "Set null");
        Check(Capture<ArgumentException>(() => copy.SetPropertyValue(StylusPointProperties.Z, 0)).ParamName == "propertyId", "Set missing");

        copy.SetPropertyValue(StylusPointProperties.X, 44);
        copy.SetPropertyValue(StylusPointProperties.Y, -33);
        Check(copy.X == 44 && copy.Y == -33, "Set coordinates");
        copy.SetPropertyValue(StylusPointProperties.NormalPressure, 512);
        Check(copy.PressureFactor == 512.0F / 1023.0F, "Set pressure");

        var zeroPressure = new StylusPointPropertyInfo(StylusPointProperties.NormalPressure, 0, 0, StylusPointPropertyUnit.None, 1);
        var zeroDescription = new StylusPointDescription(
        [
            new(StylusPointProperties.X),
            new(StylusPointProperties.Y),
            zeroPressure,
        ]);
        var zero = new StylusPoint(0, 0, 0.5F, zeroDescription, null!);
        zero.SetPropertyValue(StylusPointProperties.NormalPressure, 100);
        await Assert.That(zero.PressureFactor).IsEqualTo(0.0F);
    }

    /// <summary>Checks conversions, equality variants, and canonical hash inputs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConversionEqualityAndHashingMatchWpf()
    {
        var point = new StylusPoint(4.5, -6.25, 0.75F);
        var converted = point.ToPoint();
        var cast = (Point)point;
        var same = point;
        await Assert.That(converted == cast && converted.X == 4.5 && converted.Y == -6.25).IsTrue();
        Check(point == same && !(point != same), "Operators");
        Check(StylusPoint.Equals(point, same) && point.Equals(same) && point.Equals((object)same), "Equality overloads");
        Check(!point.Equals(null) && !point.Equals("point"), "Object inequality");
        Check(!StylusPoint.Equals(point, new StylusPoint(5, -6.25, 0.75F)), "Different X");
        Check(!StylusPoint.Equals(point, new StylusPoint(4.5, -7, 0.75F)), "Different Y");
        Check(!StylusPoint.Equals(point, new StylusPoint(4.5, -6.25, 0.25F)), "Different pressure");
        var nan = new StylusPoint(0, 0, float.NaN);
        Check(!StylusPoint.Equals(nan, nan), "NaN pressure inequality");

        var property = new StylusPointProperty(GuidFrom(3), false);
        var leftDescription = Description(property);
        var rightDescription = Description(new StylusPointProperty(property.Id, false));
        var left = new StylusPoint(1, 2, 0.5F, leftDescription, [8]);
        var right = new StylusPoint(1, 2, 0.5F, rightDescription, [8]);
        Check(StylusPoint.Equals(left, right), "Compatible description equality");
        Check(StylusPoint.Equals(left, left), "Shared description equality");
        right.SetPropertyValue(property, 9);
        Check(!StylusPoint.Equals(left, right), "Additional value inequality");
        var incompatible = new StylusPoint(1, 2, 0.5F, Description(new StylusPointProperty(GuidFrom(4), false)), [8]);
        Check(!StylusPoint.Equals(left, incompatible), "Description inequality");

        _ = default(StylusPoint).GetHashCode();
        _ = point.GetHashCode();
        _ = left.GetHashCode();
    }

    /// <summary>Checks complete runtime metadata and internal packet helpers through reflection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompleteShapeAndInternalPacketHelpersMatchWpf()
    {
        var type = typeof(StylusPoint);
        Check(type.IsPublic && type.IsValueType && !type.IsEnum, "Type shape");
        Check(type.Assembly.GetName().Name == "PresentationCore" && type.Namespace == "System.Windows.Input", "Owner");
        Check(type.GetInterfaces().Single().GetGenericTypeDefinition() == typeof(IEquatable<>), "Interface");
        Check(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length == 3, "Public constructors");
        Check(type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 2, "Public fields");
        Check(type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0, "Public events");

        var internalPoint = Internal(7, 8, 1.5F, null, [11], false, false);
        Check((float)Invoke(internalPoint, "GetUntruncatedPressureFactor") == 1.5F, "Untruncated pressure");
        Check(((int[])Invoke(internalPoint, "GetAdditionalData")).Single() == 11, "Additional data");
        Check(!(bool)Property(internalPoint, "HasDefaultPressure"), "Nondefault pressure");
        Check((bool)Property(new StylusPoint(0, 0), "HasDefaultPressure"), "Default pressure");

        var noPressureDescription = InternalDescription(-1);
        var noPressure = Internal(7, 8, 0.25F, noPressureDescription, [19], false, false);
        var noPressurePacket = (int[])Invoke(noPressure, "GetPacketData");
        Check(noPressurePacket.SequenceEqual([7, 8, 19]), "Packet without true pressure");
        var normalPacket = (int[])Invoke(new StylusPoint(7, 8, 0.25F), "GetPacketData");
        Check(normalPacket.SequenceEqual([7, 8, 255]), "Packet with pressure");
        Check(Invoke(default(StylusPoint), "GetAdditionalData") is null, "Null additional data");

        object boxed = new StylusPoint(1, 2);
        var replacement = new StylusPointDescription();
        _ = type.GetProperty(nameof(StylusPoint.Description))!.SetMethod!.Invoke(boxed, [replacement]);
        Check(ReferenceEquals(((StylusPoint)boxed).Description, replacement), "Internal description setter");
        await Assert.That(StylusPoint.MaxXY).IsEqualTo(81164736.28346430D);
        Check(StylusPoint.MinXY == -81164736.32125960D, "Minimum coordinate");
    }

    /// <summary>Creates an extended description with deterministic property metrics.</summary>
    private static StylusPointDescription Description(params StylusPointProperty[] additional) =>
        new(
        [
            new(StylusPointProperties.X),
            new(StylusPointProperties.Y),
            new(StylusPointProperties.NormalPressure),
            .. additional.Select(static property => new StylusPointPropertyInfo(property)),
        ]);

    /// <summary>Creates a description with the specified internal pressure index.</summary>
    private static StylusPointDescription InternalDescription(int pressureIndex)
    {
        var constructor = typeof(StylusPointDescription).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        var properties = new StylusPointDescription().GetStylusPointProperties();
        return (StylusPointDescription)constructor.Invoke([properties, pressureIndex]);
    }

    /// <summary>Invokes the canonical internal stylus point constructor.</summary>
    private static StylusPoint Internal(
        double x,
        double y,
        float pressure,
        StylusPointDescription? description,
        int[]? values,
        bool validateValues,
        bool validatePressure)
    {
        var constructor = typeof(StylusPoint).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        return (StylusPoint)constructor.Invoke([x, y, pressure, description, values, validateValues, validatePressure]);
    }

    /// <summary>Reads an internal property from a boxed struct.</summary>
    private static object Property(StylusPoint target, string name) =>
        typeof(StylusPoint).GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target)!;

    /// <summary>Invokes an internal method on a boxed struct.</summary>
    private static object Invoke(StylusPoint target, string name) =>
        typeof(StylusPoint).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(target, null)!;

    /// <summary>Creates a deterministic unique identifier.</summary>
    private static Guid GuidFrom(int value) => new(value, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10);

    /// <summary>Captures an expected exception.</summary>
    private static T Capture<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    /// <summary>Checks a condition.</summary>
    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

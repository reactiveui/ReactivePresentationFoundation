// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Media.Media3D;

namespace OperationsDashboard.App;

/// <summary>Evaluates the public 3D math edge cases shown by the showcase.</summary>
internal static class Math3DEdgeCases
{
    /// <summary>Runs each case independently and returns its value or exception.</summary>
    /// <returns>The ordered report lines.</returns>
    internal static string[] Run()
    {
        var projection = Matrix3D.Identity;
        projection.M34 = 1;
        projection.M44 = 0;
        var tiny = Matrix3D.Identity;
        tiny.Scale(new Vector3D(1e-200, 2e-200, 4e-200));
        var infinite = Matrix3D.Identity;
        infinite.M11 = double.PositiveInfinity;
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        return
        [
            Capture("DefaultMatrix", () => default(Matrix3D)),
            Capture("DefaultQuaternion", () => QuaternionText(default)),
            Capture("DefaultQuaternionAxis", () => default(Quaternion).Axis),
            Capture("ProjectPoint3D", () => projection.Transform(new Point3D(2, 4, 8))),
            Capture("ProjectPoint4D", () => projection.Transform(new Point4D(2, 4, 8, 1))),
            Capture("TinyHasInverse", () => tiny.HasInverse),
            Capture("TinyInverse", () => { tiny.Invert(); return tiny; }),
            Capture("InfiniteHasInverse", () => infinite.HasInverse),
            Capture("InfiniteInverse", () => { infinite.Invert(); return infinite; }),
            Capture("EmptyContainsEmpty", () => Rect3D.Empty.Contains(Rect3D.Empty)),
            Capture("UnboundedContainsInfinity", () => new Rect3D(0, 0, 0, double.PositiveInfinity, 1, 1).Contains(double.PositiveInfinity, 0, 0)),
            Capture("LargeFiniteBoundsExcludeOne", () => new Rect3D(-double.MaxValue, 0, 0, double.MaxValue, 1, 1).Contains(1, 0, 0)),
            Capture("RoundedUnionWidth", () => Rect3D.Union(new Rect3D(1e16, 0, 0, 1, 1, 1), new Rect3D(1e16, 0, 0, 1, 1, 1)).SizeX),
            Capture("InfinitePointUnionHasNaNWidth", () => double.IsNaN(Rect3D.Union(Rect3D.Empty, new Point3D(double.PositiveInfinity, 0, 0)).SizeX)),
            Capture("SubnormalVectorDivisionOverflows", () => double.IsPositiveInfinity((new Vector3D(1e-320, 0, 0) / 1e-320).X)),
            Capture("NearParallelVectorAngle", () => Vector3D.AngleBetween(new Vector3D(1, 1, 0), new Vector3D(1, 1 + 4.440892098500626e-16, 0))),
            Capture("IntersectionHasNegativeZeroWidth", () => double.IsNegative(Rect3D.Intersect(new Rect3D(0, 0, 0, negativeZero, 1, 1), new Rect3D(negativeZero, 0, 0, negativeZero, 1, 1)).SizeX)),
            Capture("FiniteContainsEmpty", () => new Rect3D(0, 0, 0, 1, 1, 1).Contains(Rect3D.Empty)),
            Capture("EmptySizeMutation", () => { var size = Size3D.Empty; size.X = 0; return size; }),
            Capture("EmptyRectMutation", () => { var rect = Rect3D.Empty; rect.Size = new Size3D(1, 2, 3); return rect; }),
            Capture("NegativeVectorToSize", () => (Size3D)new Vector3D(-1, -2, -3)),
            Capture("FrenchConverter", () => TypeDescriptor.GetConverter(typeof(Point3D)).ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1,5;2,5;3,5")),
            Capture("FrenchConverterInvariantInput", () => TypeDescriptor.GetConverter(typeof(Point3D)).ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1.5,2.5,3.5")),
            Capture("InvariantParseUnderFrenchCulture", ParseUnderFrenchCulture),
            Capture("IdentityNumericFormatting", () => QuaternionText(Quaternion.Identity)),
            Capture("SlerpNonUnit", () => QuaternionText(Quaternion.Slerp(new Quaternion(0, 0, 0, 2), new Quaternion(0, 0, 4, 0), 0.5))),
            Capture("SlerpAntipodal", () => QuaternionText(Quaternion.Slerp(new Quaternion(0, 0, 0, 1), new Quaternion(0, 0, 0, -1), 0.5, false))),
            Capture("ZeroQuaternionNormalize", () => { var q = new Quaternion(0, 0, 0, 0); q.Normalize(); return QuaternionText(q); }),
            Capture("TinyQuaternionNormalize", () => { var q = new Quaternion(1e-200, 0, 0, 0); q.Normalize(); return QuaternionText(q); }),
            Capture("HugeQuaternionNormalize", () => { var q = new Quaternion(3e300, 4e300, 0, 0); q.Normalize(); return QuaternionText(q); }),
            Capture("TinyQuaternionInverse", () => { var q = new Quaternion(1e-200, 0, 0, 0); q.Invert(); return QuaternionText(q); }),
            Capture("HugeQuaternionInverse", () => { var q = new Quaternion(3e300, 4e300, 0, 0); q.Invert(); return QuaternionText(q); }),
            Capture("IdentityQuaternionMultiplyInfinity", () => QuaternionText(Quaternion.Identity * new Quaternion(double.PositiveInfinity, 0, 0, 1))),
            Capture("IdentityQuaternionAdditionKeepsNegativeZero", () => double.IsNegative((Quaternion.Identity + new Quaternion(-0D, 0, 0, 1)).X)),
            Capture("ConjugatedIdentityMultiplyInfinity", () => { var q = Quaternion.Identity; q.Conjugate(); return QuaternionText(q * new Quaternion(double.PositiveInfinity, 0, 0, 1)); }),
            Capture("QuaternionNormalizedInsideTolerance", () => new Quaternion(0, 0, 0, 1.0000000000000009).IsNormalized),
            Capture("QuaternionNormalizedAtTolerance", () => new Quaternion(0, 0, 0, 1.0000000000000011).IsNormalized),
            Capture("Math3DTypesSerializable", () => new[] { typeof(Point3D), typeof(Vector3D), typeof(Point4D), typeof(Size3D), typeof(Rect3D), typeof(Quaternion), typeof(Matrix3D) }.All(type => Attribute.IsDefined(type, typeof(SerializableAttribute)))),
            Capture("Geometry2DTypesSerializable", () => new[] { typeof(Point), typeof(Vector), typeof(Size), typeof(Rect), typeof(Matrix) }.All(type => Attribute.IsDefined(type, typeof(SerializableAttribute)))),
            Capture("ThicknessLocalizationUnreadable", () => Attribute.GetCustomAttribute(typeof(Thickness), typeof(LocalizabilityAttribute)) is LocalizabilityAttribute { Category: LocalizationCategory.None, Readability: Readability.Unreadable }),
            Capture("ThicknessInvariantText", () => new Thickness(double.NaN, 1.5, 2, 3).ToString()),
            Capture("ThicknessFrenchAutoRoundTrip", () => new ThicknessConverter().ConvertTo(null, CultureInfo.GetCultureInfo("fr-FR"), new ThicknessConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "auto;1,5;2;3"), typeof(string))),
            Capture("ThicknessGermanGrouped", () => new ThicknessConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("de-DE"), "1.234,5px;2;3;4")),
            Capture("ThicknessBareUnit", () => new ThicknessConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "px")),
            Capture("ThicknessHashUsesSides", () => new Thickness(1, 2, 3, 4).GetHashCode() == HashCode.Combine(1D, 2D, 3D, 4D)),
            Capture("ScrollBarRequiredPatternSets", () => ControlType.ScrollBar.GetRequiredPatternSets().Length),
            Capture("ControlTypePropertyArraysAreDistinct", () => !ReferenceEquals(ControlType.ScrollBar.GetRequiredProperties(), ControlType.ScrollBar.GetRequiredProperties())),
            Capture("ControlTypeFrenchButton", () => DescribeControlTypes("fr-FR", false)),
            Capture("ControlTypeEnglishViews", () => DescribeControlTypes("en-US", true)),
            Capture("AutomationIdentifierComparison", () => { var identifier = ControlType.Button; object other = new(); return identifier.CompareTo(other) == unchecked(identifier.GetHashCode() - other.GetHashCode()); }),
            Capture("AutomationIdentifierNullComparison", () => ControlType.Button.CompareTo(null!)),
            Capture("AutomationProviderZeroHandle", () => AutomationInteropProvider.HostProviderFromHandle(IntPtr.Zero)),
            Capture("AutomationProviderInvalidNotification", () =>
            {
                AutomationInteropProvider.RaiseAutomationEvent(AutomationElementIdentifiers.NotificationEvent, new DiagnosticProvider(), new AutomationEventArgs(AutomationElementIdentifiers.NotificationEvent));
                return "accepted";
            }),
            Capture("AutomationProviderGenericStructure", () =>
            {
                AutomationInteropProvider.RaiseAutomationEvent(AutomationElementIdentifiers.MenuOpenedEvent, new DiagnosticProvider(), new StructureChangedEventArgs(StructureChangeType.ChildAdded, [1]));
                return true;
            }),
            Capture("CornerRadiusNumericConversion", () => new CornerRadiusConverter().ConvertFrom(null, CultureInfo.InvariantCulture, 2)),
            Capture("CornerRadiusGermanGrouped", () => new CornerRadiusConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("de-DE"), "1.234,5;2;3;4")),
            Capture("CornerRadiusDescriptor", () => ((InstanceDescriptor)new CornerRadiusConverter().ConvertTo(null, CultureInfo.InvariantCulture, new CornerRadius(1, 2, 3, 4), typeof(InstanceDescriptor))!).Invoke()),
            Capture("RectInflateNaNIsEmpty", () => Rect.Inflate(new Rect(0, 0, 1, 1), double.NaN, 0).IsEmpty),
            Capture("RectTransformRetainsGeneralMatrixPath", () =>
            {
                var matrix = Matrix.Identity;
                matrix.M12 = 0;
                var rect = Rect.Transform(new Rect(0, 0, double.PositiveInfinity, 1), matrix);
                return double.IsNaN(rect.Y) && double.IsNaN(rect.Height);
            }),
            Capture("RectReflectionHasNegativeZeroWidth", () => double.IsNegative(Rect.Transform(new Rect(0, 0, 0, 1), new Matrix(-1, 0, 0, 1, 0, 0)).Width)),
            Capture("ZeroAxisQuaternion", () => QuaternionText(new Quaternion(new Vector3D(), 45))),
            Capture("TinyAxisQuaternion", () => QuaternionText(new Quaternion(new Vector3D(1e-200, 0, 0), 45))),
            Capture("HugeAxisQuaternion", () => QuaternionText(new Quaternion(new Vector3D(3e300, 4e300, 0), 90))),
            Capture("NegativeIdentityAngle", () => new Quaternion(0, 0, 0, -1).Angle),
            Capture("ZeroQuaternionAngle", () => new Quaternion(0, 0, 0, 0).Angle),
            Capture("TinyQuaternionAngle", () => new Quaternion(1e-200, 0, 0, 1e-200).Angle),
            Capture("InfiniteWQuaternionAngle", () => new Quaternion(1, 0, 0, double.PositiveInfinity).Angle),
            Capture("NegativeZeroWQuaternionAngle", () => new Quaternion(0, 0, 0, negativeZero).Angle),
            Capture("NonUnitRotate", () => { var matrix = Matrix3D.Identity; matrix.Rotate(new Quaternion(0, 0, 2, 2)); return matrix.Transform(new Point3D(1, 0, 0)); }),
        ];
    }

    /// <summary>Runs one observation, formatting values invariantly and preserving the exception type.</summary>
    private static string Capture(string name, Func<object?> operation)
    {
        try
        {
            var result = operation();
            var value = result is IFormattable formatted ? formatted.ToString(null, CultureInfo.InvariantCulture) : result?.ToString();
            return $"{name}: {value ?? "null"}";
        }
        catch (Exception error)
        {
            return $"{name}: {error.GetType().FullName}";
        }
    }

    /// <summary>Provides a non-native target for argument-validation observations.</summary>
    private sealed class DiagnosticProvider : IRawElementProviderSimple
    {
        /// <inheritdoc/>
        public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

        /// <inheritdoc/>
        public IRawElementProviderSimple HostRawElementProvider => null!;

        /// <inheritdoc/>
        public object GetPatternProvider(int patternId) => null!;

        /// <inheritdoc/>
        public object GetPropertyValue(int propertyId) => null!;
    }

    /// <summary>Reads control-type resource descriptions in a selected UI culture.</summary>
    private static string DescribeControlTypes(string cultureName, bool views)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            return views
                ? $"{ControlType.List.LocalizedControlType}|{ControlType.Tree.LocalizedControlType}|{ControlType.TreeItem.LocalizedControlType}"
                : ControlType.Button.LocalizedControlType;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Formats a quaternion with round-trip numeric formatting.</summary>
    private static string QuaternionText(Quaternion value) => ((IFormattable)value).ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Parses invariant text under a French culture and restores the caller's culture.</summary>
    private static object ParseUnderFrenchCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            return Point3D.Parse("1.5,2.5,3.5");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}

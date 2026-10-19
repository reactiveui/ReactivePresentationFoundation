// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete WPF 10.0.13 GeometryHitTestResult carrier contract and its internal base seam.</summary>
[NotInParallel]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1000", Justification = "Focused reflection checks favor direct contract expressions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small metadata inventories are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Raw metadata flags and undefined enum boundaries are pinned contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated contract assertions remain independently diagnosable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1521", Justification = "Single-row metadata assertions preserve the reviewed inventory.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1600", Justification = "Private focused-test helpers are described by their callers.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1611", Justification = "Private helper parameters are self-describing.")]
public sealed class GeometryHitTestResultTests
{
    private const BindingFlags DeclaredMembers =
        BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly NullabilityInfoContext s_nullability = new();

    /// <summary>The result preserves both input identities and every enum bit pattern without invoking rendering.</summary>
    [Test]
    public void ConstructorPreservesVisualAndIntersectionDetail()
    {
        Visual visual = new DrawingVisual();
        foreach (var raw in new[]
        {
            (int)IntersectionDetail.NotCalculated,
            (int)IntersectionDetail.Empty,
            (int)IntersectionDetail.FullyInside,
            (int)IntersectionDetail.FullyContains,
            (int)IntersectionDetail.Intersects,
            -1,
            5,
            int.MinValue,
            int.MaxValue,
        })
        {
            var detail = (IntersectionDetail)raw;
            var result = new GeometryHitTestResult(visual, detail);
            HitTestResult asBase = result;

            Require(ReferenceEquals(result.VisualHit, visual), "The strongly typed property must preserve visual identity.");
            Require(ReferenceEquals(asBase.VisualHit, visual), "The base property must expose the same visual identity.");
            Require(result.IntersectionDetail == detail, "Every intersection-detail bit pattern must be retained exactly.");
        }
    }

    /// <summary>The nullable-oblivious constructor performs no explicit guard and both properties return the retained null.</summary>
    [Test]
    public void ConstructorPreservesCanonicalNullBehavior()
    {
        var direct = new GeometryHitTestResult(null!, (IntersectionDetail)(-1));
        Require(direct.VisualHit is null, "An oblivious direct call must retain null.");
        Require(((HitTestResult)direct).VisualHit is null, "The base view must retain the same null.");

        var constructor = typeof(GeometryHitTestResult).GetConstructor(
            [typeof(Visual), typeof(IntersectionDetail)])!;
        var reflected = (GeometryHitTestResult)constructor.Invoke([null, IntersectionDetail.Intersects]);
        Require(reflected.VisualHit is null, "Reflection construction with null must succeed and return null.");
        Require(((HitTestResult)reflected).VisualHit is null, "The reflected base view must return null.");
        Require(reflected.IntersectionDetail == IntersectionDetail.Intersects, "Null visual storage must not alter the detail.");
    }

    /// <summary>The new overload initializes current base storage while the existing parameterless seam remains usable.</summary>
    [Test]
    public void BaseConstructorSeamsPreserveExistingBehavior()
    {
        Visual first = new DrawingVisual();
        var geometry = new GeometryHitTestResult(first, IntersectionDetail.Empty);
        Require(ReferenceEquals(((HitTestResult)geometry).VisualHit, first), "The new overload must initialize base storage.");

        Visual second = new DrawingVisual();
        var point = new PointHitTestResult(second, new Point(1, 2));
        Require(ReferenceEquals(((HitTestResult)point).VisualHit, second), "The existing parameterless base seam must remain operational.");
    }

    /// <summary>The selected type retains its exact owner, hierarchy, flags, members, parameters, field, and oblivious references.</summary>
    [Test]
    public void MetadataMatchesPinnedReferenceAndRuntimeShape()
    {
        var type = typeof(GeometryHitTestResult);
        Require(type.Assembly.GetName().Name == "PresentationCore", "The physical owner must be PresentationCore.");
        Require(type.FullName == "System.Windows.Media.GeometryHitTestResult", "The canonical full name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit), "Type flags must be Public and BeforeFieldInit.");
        Require(type.BaseType == typeof(HitTestResult), "The direct base must be HitTestResult.");
        Require(type.GetInterfaces().Length == 0, "The type must implement no interfaces.");
        Require(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "The type must declare no nested types.");
        Require(type.GetEvents(DeclaredMembers).Length == 0, "The type must declare no events.");
        Require(type.TypeInitializer is null, "The type must declare no static constructor.");
        Require(type.GetCustomAttributesData().Count == 0, "The type must declare no emitted custom attributes.");

        var constructors = type.GetConstructors(DeclaredMembers);
        Require(constructors.Length == 1, "The type must declare one constructor.");
        var constructor = constructors[0];
        Require(
            constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName),
            "Constructor flags must match.");
        Require(constructor.GetCustomAttributesData().Count == 0, "The constructor must declare no custom attributes.");
        VerifyParameters(constructor, [typeof(Visual), typeof(IntersectionDetail)], ["visualHit", "intersectionDetail"]);
        Require(s_nullability.Create(constructor.GetParameters()[0]).ReadState == NullabilityState.Unknown, "visualHit must remain nullable-oblivious.");

        var properties = type.GetProperties(DeclaredMembers);
        Require(properties.Length == 2, "The type must declare two properties.");
        var detail = type.GetProperty(nameof(GeometryHitTestResult.IntersectionDetail), DeclaredMembers)!;
        var visual = type.GetProperty(nameof(GeometryHitTestResult.VisualHit), DeclaredMembers)!;
        VerifyGetterOnlyProperty(detail, typeof(IntersectionDetail));
        VerifyGetterOnlyProperty(visual, typeof(Visual));
        Require(detail.GetCustomAttributesData().Count == 0 && visual.GetCustomAttributesData().Count == 0, "Both properties must declare no custom attributes.");
        Require(visual.GetMethod!.GetBaseDefinition() == visual.GetMethod, "The strongly typed getter must hide rather than override.");
        Require(typeof(HitTestResult).GetProperty(nameof(HitTestResult.VisualHit), DeclaredMembers)!.PropertyType == typeof(DependencyObject), "The hidden base property must remain DependencyObject-typed.");
        Require(s_nullability.Create(visual).ReadState == NullabilityState.Unknown, "The strongly typed VisualHit return must remain nullable-oblivious.");

        var field = type.GetField("_intersectionDetail", DeclaredMembers)!;
        Require(type.GetFields(DeclaredMembers).Length == 1, "The type must retain one private field.");
        Require(field.Attributes == FieldAttributes.Private && field.FieldType == typeof(IntersectionDetail), "The mutable private field metadata must match.");
        Require(type.GetMethods(DeclaredMembers).Length == 2, "The type must declare exactly two accessors.");
    }

    /// <summary>The internal seam adds no public/protected HitTestResult declaration and retains the previous constructor.</summary>
    [Test]
    public void HitTestResultPublicSurfaceHasZeroDrift()
    {
        var type = typeof(HitTestResult);
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "Base type flags must remain unchanged.");
        Require(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "The base must expose no public constructor.");
        Require(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(value => value.Name).SequenceEqual(["VisualHit"]), "The base public property inventory must remain unchanged.");
        Require(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(value => value.Name).SequenceEqual(["get_VisualHit"]), "The base public method inventory must remain unchanged.");
        Require(type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).All(value => !value.IsFamily && !value.IsFamilyOrAssembly), "The base must gain no protected field.");

        var constructors = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 2, "Both internal base constructors must exist.");
        var parameterless = constructors.Single(value => value.GetParameters().Length == 0);
        var visual = constructors.Single(value => value.GetParameters().Length == 1);
        const MethodAttributes Expected = MethodAttributes.Assembly |
            MethodAttributes.HideBySig |
            MethodAttributes.SpecialName |
            MethodAttributes.RTSpecialName;
        Require(parameterless.Attributes == Expected && visual.Attributes == Expected, "Both internal constructor flags must match.");
        VerifyParameters(visual, [typeof(DependencyObject)], ["visualHit"]);
        Require(s_nullability.Create(visual.GetParameters()[0]).ReadState == NullabilityState.Unknown, "The internal visual seam must remain oblivious.");
    }

    private static void VerifyGetterOnlyProperty(PropertyInfo property, Type propertyType)
    {
        Require(property.Attributes == PropertyAttributes.None && property.PropertyType == propertyType, "Property metadata must match.");
        Require(property.GetIndexParameters().Length == 0 && property.SetMethod is null, "The property must be getter-only and non-indexed.");
        Require(property.GetMethod?.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName), "Getter flags must match.");
    }

    private static void VerifyParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        Require(parameters.Select(value => value.ParameterType).SequenceEqual(types), "Parameter types must match.");
        Require(parameters.Select(value => value.Name).SequenceEqual(names), "Parameter names must match.");
        Require(Array.TrueForAll(parameters, static value => !value.HasDefaultValue && !value.IsOptional), "Parameters must have no defaults.");
    }

    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the declared WPF StreamGeometry and StreamGeometryContext contracts.</summary>
public sealed class StreamGeometryContractTests
{
    /// <summary>The WPF isStroked parameter name.</summary>
    private const string StrokedParameter = "isStroked";

    /// <summary>The WPF isSmoothJoin parameter name.</summary>
    private const string SmoothParameter = "isSmoothJoin";

    /// <summary>The WPF points parameter name.</summary>
    private const string PointsParameter = "points";

    /// <summary>The number of path-writing methods plus Close on StreamGeometryContext.</summary>
    private const int ContextPublicMethods = 9;

    /// <summary>The number of protected methods declared by WPF StreamGeometry.</summary>
    private const int GeometryProtectedMethods = 6;

    /// <summary>Selects public instance members declared by the requested type.</summary>
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>Selects declared members, including explicit interface methods.</summary>
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>StreamGeometry declares its fill rule, bounds, and stream operations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryDeclaresWpfMembers()
    {
        Type type = typeof(StreamGeometry);
        await Assert.That(type.GetConstructors(PublicInstance).Length).IsEqualTo(1);
        await Assert.That(type.GetField(nameof(StreamGeometry.FillRuleProperty), Declared)?.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(type.GetProperty(nameof(StreamGeometry.Bounds), PublicInstance)?.PropertyType).IsEqualTo(typeof(Rect));
        await Assert.That(type.GetProperty(nameof(StreamGeometry.FillRule), PublicInstance)?.PropertyType).IsEqualTo(typeof(FillRule));
        await Assert.That(type.GetMethod(nameof(StreamGeometry.Clear), PublicInstance)?.GetParameters().Length).IsEqualTo(0);
        await Assert.That(type.GetMethod(nameof(StreamGeometry.Open), PublicInstance)?.ReturnType).IsEqualTo(typeof(StreamGeometryContext));
        await Assert.That(type.GetMethod(nameof(StreamGeometry.Clone), PublicInstance)?.ReturnType).IsEqualTo(type);
        await Assert.That(type.GetMethod(nameof(StreamGeometry.CloneCurrentValue), PublicInstance)?.ReturnType).IsEqualTo(type);
        await Assert.That(type.GetMethod(nameof(StreamGeometry.IsEmpty), PublicInstance)?.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(type.GetMethod(nameof(StreamGeometry.MayHaveCurves), PublicInstance)?.ReturnType).IsEqualTo(typeof(bool));
    }

    /// <summary>StreamGeometryContext declares the WPF path operations and Close.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextDeclaresWpfMethods()
    {
        Type type = typeof(StreamGeometryContext);
        await Assert.That(type.GetMethods(PublicInstance).Length).IsEqualTo(ContextPublicMethods);
        await AssertContextMethod(nameof(StreamGeometryContext.BeginFigure), [typeof(Point), typeof(bool), typeof(bool)], ["startPoint", "isFilled", "isClosed"]);
        await AssertContextMethod(nameof(StreamGeometryContext.LineTo), [typeof(Point), typeof(bool), typeof(bool)], ["point", StrokedParameter, SmoothParameter]);
        await AssertContextMethod(
            nameof(StreamGeometryContext.BezierTo),
            [typeof(Point), typeof(Point), typeof(Point), typeof(bool), typeof(bool)],
            ["point1", "point2", "point3", StrokedParameter, SmoothParameter]);
        await AssertContextMethod(nameof(StreamGeometryContext.QuadraticBezierTo), [typeof(Point), typeof(Point), typeof(bool), typeof(bool)], ["point1", "point2", StrokedParameter, SmoothParameter]);
        await AssertContextMethod(nameof(StreamGeometryContext.PolyLineTo), [typeof(IList<Point>), typeof(bool), typeof(bool)], [PointsParameter, StrokedParameter, SmoothParameter]);
        await AssertContextMethod(nameof(StreamGeometryContext.PolyBezierTo), [typeof(IList<Point>), typeof(bool), typeof(bool)], [PointsParameter, StrokedParameter, SmoothParameter]);
        await AssertContextMethod(nameof(StreamGeometryContext.PolyQuadraticBezierTo), [typeof(IList<Point>), typeof(bool), typeof(bool)], [PointsParameter, StrokedParameter, SmoothParameter]);
        await AssertContextMethod(
            nameof(StreamGeometryContext.ArcTo),
            [typeof(Point), typeof(Size), typeof(double), typeof(bool), typeof(SweepDirection), typeof(bool), typeof(bool)],
            ["point", "size", "rotationAngle", "isLargeArc", "sweepDirection", StrokedParameter, SmoothParameter]);
        MethodInfo? close = type.GetMethod(nameof(StreamGeometryContext.Close), PublicInstance);
        await Assert.That(close?.GetParameters().Length).IsEqualTo(0);
        await Assert.That(close?.IsVirtual).IsTrue();
    }

    /// <summary>IDisposable is implemented explicitly by the context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextDisposalIsExplicit()
    {
        InterfaceMapping mapping = typeof(StreamGeometryContext).GetInterfaceMap(typeof(IDisposable));
        await Assert.That(mapping.TargetMethods.Length).IsEqualTo(1);
        MethodInfo dispose = mapping.TargetMethods[0];
        await Assert.That(dispose.Name).IsEqualTo("System.IDisposable.Dispose");
        await Assert.That(dispose.IsPrivate).IsTrue();
        await Assert.That(dispose.IsFinal).IsTrue();
        await Assert.That(dispose.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(dispose.GetParameters().Length).IsEqualTo(0);
        await Assert.That(typeof(StreamGeometryContext).GetMethod("Dispose", PublicInstance)).IsNull();
    }

    /// <summary>StreamGeometry declares the six protected WPF hooks without a FreezeCore override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryProtectedHooksMatchWpf()
    {
        Type type = typeof(StreamGeometry);
        int count = 0;
        foreach (MethodInfo method in type.GetMethods(Declared))
        {
            if (method.IsFamily)
            {
                count++;
            }
        }

        await Assert.That(count).IsEqualTo(GeometryProtectedMethods);
        await Assert.That(type.GetMethod("FreezeCore", Declared)).IsNull();
        await Assert.That(type.GetMethod("CreateInstanceCore", Declared)?.ReturnType).IsEqualTo(typeof(Freezable));
        await Assert.That(type.GetMethod("OnChanged", Declared)?.ReturnType).IsEqualTo(typeof(void));
        foreach (string name in new[] { "CloneCore", "CloneCurrentValueCore", "GetAsFrozenCore", "GetCurrentValueAsFrozenCore" })
        {
            MethodInfo? method = type.GetMethod(name, Declared);
            await Assert.That(method?.ReturnType).IsEqualTo(typeof(void));
            ParameterInfo[] parameters = method!.GetParameters();
            await Assert.That(parameters.Length).IsEqualTo(1);
            await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(Freezable));
            await Assert.That(parameters[0].Name).IsEqualTo("source");
        }
    }

    /// <summary>Accessible declared reference members preserve WPF's oblivious nullability metadata.</summary>
    /// <param name="type">The stream geometry type to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(StreamGeometry))]
    [Arguments(typeof(StreamGeometryContext))]
    public async Task DeclaredReferenceMembersAreOblivious(Type type)
    {
        NullabilityInfoContext context = new();
        await CheckFieldsAndProperties(type, context);
        foreach (ConstructorInfo constructor in type.GetConstructors(Declared))
        {
            if (Accessible(constructor))
            {
                await CheckParameters(constructor, context);
            }
        }

        foreach (MethodInfo method in type.GetMethods(Declared))
        {
            if (Accessible(method))
            {
                if (!method.ReturnType.IsValueType)
                {
                    await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
                }

                await CheckParameters(method, context);
            }
        }
    }

    /// <summary>Checks a context method's exact parameter types and names.</summary>
    /// <param name="name">The method name.</param>
    /// <param name="types">The WPF parameter types.</param>
    /// <param name="names">The WPF parameter names.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertContextMethod(string name, Type[] types, string[] names)
    {
        MethodInfo? method = typeof(StreamGeometryContext).GetMethod(name, PublicInstance, null, types, null);
        await Assert.That(method is not null).IsTrue();
        ParameterInfo[] parameters = method!.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(names.Length);
        for (int index = 0; index < parameters.Length; index++)
        {
            await Assert.That(parameters[index].Name).IsEqualTo(names[index]);
        }
    }

    /// <summary>Checks accessible reference fields and properties.</summary>
    /// <param name="type">The declaring type.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckFieldsAndProperties(Type type, NullabilityInfoContext context)
    {
        foreach (FieldInfo field in type.GetFields(Declared))
        {
            if ((field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly) && !field.FieldType.IsValueType)
            {
                await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        foreach (PropertyInfo property in type.GetProperties(Declared))
        {
            if (property.GetMethod is { } getter && Accessible(getter) && !property.PropertyType.IsValueType)
            {
                NullabilityInfo info = context.Create(property);
                await Assert.That(info.ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(info.WriteState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Identifies public and protected declared members.</summary>
    /// <param name="method">The method or constructor.</param>
    /// <returns>Whether callers or derived types can access it.</returns>
    private static bool Accessible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    /// <summary>Checks reference parameters on an accessible method or constructor.</summary>
    /// <param name="member">The method or constructor.</param>
    /// <param name="context">The metadata reader.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckParameters(MethodBase member, NullabilityInfoContext context)
    {
        foreach (ParameterInfo parameter in member.GetParameters())
        {
            Type parameterType = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType()! : parameter.ParameterType;
            if (!parameterType.IsValueType)
            {
                await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }
}

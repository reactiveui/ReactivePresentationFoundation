// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the ink canvas event contracts against WPF 10.0.13.</summary>
public sealed class InkCanvasEventTests
{
    /// <summary>Checks the public carrier and delegate shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicShape()
    {
        await CheckCarrier(typeof(InkCanvasStrokesReplacedEventArgs), typeof(EventArgs), "NewStrokes,PreviousStrokes");
        await CheckCarrier(typeof(InkCanvasStrokeErasingEventArgs), typeof(CancelEventArgs), "Stroke");
        await CheckDelegate(typeof(InkCanvasStrokesReplacedEventHandler), typeof(InkCanvasStrokesReplacedEventArgs));
        await CheckDelegate(typeof(InkCanvasStrokeErasingEventHandler), typeof(InkCanvasStrokeErasingEventArgs));
    }

    /// <summary>Checks collection identity and null argument precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementConstructor()
    {
        var constructor = typeof(InkCanvasStrokesReplacedEventArgs).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
        await Assert.That(constructor.IsAssembly).IsTrue();
        await Assert.That(ConstructorSignature(constructor)).IsEqualTo("StrokeCollection newStrokes,StrokeCollection previousStrokes");
        var current = new StrokeCollection();
        var previous = new StrokeCollection();
        var args = (InkCanvasStrokesReplacedEventArgs)constructor.Invoke([current, previous]);
        await Assert.That(ReferenceEquals(args.NewStrokes, current)).IsTrue();
        await Assert.That(ReferenceEquals(args.PreviousStrokes, previous)).IsTrue();
        await CheckNull(constructor, [null, previous], "newStrokes");
        await CheckNull(constructor, [current, null], "previousStrokes");
        await CheckNull(constructor, [null, null], "newStrokes");
    }

    /// <summary>Checks stroke identity, cancellation and null argument behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ErasingConstructor()
    {
        var constructor = typeof(InkCanvasStrokeErasingEventArgs).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
        await Assert.That(constructor.IsAssembly).IsTrue();
        await Assert.That(ConstructorSignature(constructor)).IsEqualTo("Stroke stroke");
        var stroke = new Stroke(new StylusPointCollection([new StylusPoint(1, 1)]));
        var args = (InkCanvasStrokeErasingEventArgs)constructor.Invoke([stroke]);
        await Assert.That(ReferenceEquals(args.Stroke, stroke)).IsTrue();
        await Assert.That(args.Cancel).IsFalse();
        args.Cancel = true;
        await Assert.That(args.Cancel).IsTrue();
        args.Cancel = false;
        await Assert.That(args.Cancel).IsFalse();
        await CheckNull(constructor, [null], "stroke");
    }

    /// <summary>Checks the reference member nullability metadata against WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReferenceMemberNullabilityIsUnknown()
    {
        var context = new NullabilityInfoContext();
        foreach (var carrier in new[] { typeof(InkCanvasStrokesReplacedEventArgs), typeof(InkCanvasStrokeErasingEventArgs) })
        {
            var constructor = carrier.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
            foreach (var parameter in constructor.GetParameters())
            {
                await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }

            foreach (var property in carrier.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                await Assert.That(context.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        foreach (var delegateType in new[] { typeof(InkCanvasStrokesReplacedEventHandler), typeof(InkCanvasStrokeErasingEventHandler) })
        {
            foreach (var methodName in new[] { "Invoke", "BeginInvoke", "EndInvoke" })
            {
                foreach (var parameter in delegateType.GetMethod(methodName)!.GetParameters())
                {
                    await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
                }
            }
        }
    }

    /// <summary>Checks typed delegate invocation and cancellation propagation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelegatesPreserveSenderArgumentsAndInvocationOrder()
    {
        var sender = new object();
        var replacementConstructor = typeof(InkCanvasStrokesReplacedEventArgs).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
        var replacement = (InkCanvasStrokesReplacedEventArgs)replacementConstructor.Invoke([new StrokeCollection(), new StrokeCollection()]);
        object? observedSender = null;
        InkCanvasStrokesReplacedEventArgs? observedReplacement = null;
        var calls = new List<int>();
        InkCanvasStrokesReplacedEventHandler first = (actualSender, actualArgs) =>
        {
            observedSender = actualSender;
            observedReplacement = actualArgs;
            calls.Add(1);
        };
        const int SecondCall = 2;
        InkCanvasStrokesReplacedEventHandler second = (_, _) => calls.Add(SecondCall);
        var replacementHandler = first + second;
        replacementHandler(sender, replacement);
        await Assert.That(ReferenceEquals(observedSender, sender)).IsTrue();
        await Assert.That(ReferenceEquals(observedReplacement, replacement)).IsTrue();
        await Assert.That(string.Join(",", calls)).IsEqualTo("1,2");
        calls.Clear();
        replacementHandler -= first;
        replacementHandler!(sender, replacement);
        await Assert.That(string.Join(",", calls)).IsEqualTo("2");

        var stroke = new Stroke(new StylusPointCollection([new StylusPoint(1, 1)]));
        var erasingConstructor = typeof(InkCanvasStrokeErasingEventArgs).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
        var erasing = (InkCanvasStrokeErasingEventArgs)erasingConstructor.Invoke([stroke]);
        InkCanvasStrokeErasingEventArgs? observedErasing = null;
        observedSender = null;
        void HandleErasing(object actualSender, InkCanvasStrokeErasingEventArgs actualArgs)
        {
            observedSender = actualSender;
            observedErasing = actualArgs;
            actualArgs.Cancel = true;
        }

        ((InkCanvasStrokeErasingEventHandler)HandleErasing)(sender, erasing);
        await Assert.That(ReferenceEquals(observedSender, sender)).IsTrue();
        await Assert.That(ReferenceEquals(observedErasing, erasing)).IsTrue();
        await Assert.That(erasing.Cancel).IsTrue();
    }

    /// <summary>Checks carrier metadata.</summary>
    /// <param name="type">The type.</param>
    /// <param name="parent">The parent.</param>
    /// <param name="properties">The properties.</param>
    /// <returns>The result.</returns>
    private static async Task CheckCarrier(Type type, Type parent, string properties)
    {
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(parent);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Length).IsEqualTo(1);
        await Assert.That(type.GetEvents(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
        await Assert.That(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
        var declared = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        var names = new List<string>();
        foreach (var property in declared)
        {
            names.Add(property.Name);
        }

        names.Sort(StringComparer.Ordinal);
        await Assert.That(string.Join(",", names)).IsEqualTo(properties);
        foreach (var property in declared)
        {
            await Assert.That(property.CanRead).IsTrue();
            await Assert.That(property.CanWrite).IsFalse();
            await Assert.That(property.GetMethod!.IsVirtual).IsFalse();
            await Assert.That(property.PropertyType).IsEqualTo(property.Name == "Stroke" ? typeof(Stroke) : typeof(StrokeCollection));
        }

        await Assert.That(type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Length).IsEqualTo(declared.Length);
    }

    /// <summary>Checks delegate metadata.</summary>
    /// <param name="type">The type.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The result.</returns>
    private static async Task CheckDelegate(Type type, Type argument)
    {
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(MulticastDelegate));
        var invoke = type.GetMethod("Invoke")!;
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        var parameters = invoke.GetParameters();
        const int ParameterCount = 2;
        await Assert.That(parameters.Length).IsEqualTo(ParameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(parameters[0].Name).IsEqualTo("sender");
        await Assert.That(parameters[1].ParameterType).IsEqualTo(argument);
        await Assert.That(parameters[1].Name).IsEqualTo("e");
    }

    /// <summary>Formats constructor metadata.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <returns>The result.</returns>
    private static string ConstructorSignature(ConstructorInfo constructor)
    {
        var names = new List<string>();
        foreach (var parameter in constructor.GetParameters())
        {
            names.Add($"{parameter.ParameterType.Name} {parameter.Name}");
        }

        return string.Join(",", names);
    }

    /// <summary>Checks reflected null validation.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The result.</returns>
    private static async Task CheckNull(ConstructorInfo constructor, object?[] arguments, string parameter)
    {
        var error = await Assert.That(() => constructor.Invoke(arguments)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)error!.InnerException!).ParamName).IsEqualTo(parameter);
    }
}

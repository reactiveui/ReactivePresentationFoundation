// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Emit;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive ink-canvas selection editing event contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories are clearer as direct assertions and are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Metadata arities and IL opcodes are canonical contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated assertion suffixes keep each metadata failure self-contained.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "Each reflection test keeps one cohesive contract inventory reviewable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1600", Justification = "Private focused-test members are described by their surrounding assertions.")]
public sealed class InkCanvasSelectionEditingEventArgsTests
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance |
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Dictionary<ushort, OpCode> IlOpcodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(static field => (OpCode)field.GetValue(null)!)
        .ToDictionary(static opcode => unchecked((ushort)opcode.Value));

    private static readonly ConstructorInfo Constructor = typeof(InkCanvasSelectionEditingEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(Rect), typeof(Rect)],
        null)!;

    /// <summary>The constructor snapshots both input structs and initializes inherited cancellation independently.</summary>
    [Test]
    public void ConstructorPreservesIndependentRectangleValues()
    {
        var oldRectangle = new Rect(-12.5, 8.25, 640.5, 480.75);
        var newRectangle = new Rect(100.25, -20.5, 300.75, 200.125);
        var expectedOld = oldRectangle;
        var expectedNew = newRectangle;
        var value = Create(oldRectangle, newRectangle);

        oldRectangle.Offset(1000, 2000);
        newRectangle.Offset(-1000, -2000);

        Require(value.OldRectangle == expectedOld, "OldRectangle must preserve the constructor value.");
        Require(value.NewRectangle == expectedNew, "NewRectangle must preserve the constructor value.");
        Require(!value.Cancel, "The inherited Cancel value must default to false.");
    }

    /// <summary>NewRectangle and Cancel mutate independently while OldRectangle remains fixed.</summary>
    [Test]
    public void MutableValuesRoundTripIndependently()
    {
        var oldRectangle = new Rect(-0.0, 4.5, double.PositiveInfinity, 9.25);
        var initialNew = Rect.Empty;
        var replacement = new Rect(double.NegativeInfinity, -0.0, double.PositiveInfinity, double.PositiveInfinity);
        var value = Create(oldRectangle, initialNew);

        value.NewRectangle = replacement;
        value.Cancel = true;

        Require(value.OldRectangle == oldRectangle, "Mutating NewRectangle must not change OldRectangle.");
        Require(value.NewRectangle == replacement, "NewRectangle must preserve every scalar component.");
        Require(value.Cancel, "Cancel must round-trip true independently.");

        value.NewRectangle = initialNew;
        value.Cancel = false;
        Require(value.NewRectangle == initialNew && !value.Cancel, "Both mutable values must round-trip back independently.");
    }

    /// <summary>Getter-returned rectangle copies cannot mutate the stored payload.</summary>
    [Test]
    public void GetterValuesAreStructCopies()
    {
        var value = Create(new(1, 2, 3, 4), new(5, 6, 7, 8));
        var oldCopy = value.OldRectangle;
        var newCopy = value.NewRectangle;

        oldCopy.Offset(10, 20);
        newCopy.Offset(30, 40);

        Require(value.OldRectangle == new Rect(1, 2, 3, 4), "OldRectangle getter must return a value copy.");
        Require(value.NewRectangle == new Rect(5, 6, 7, 8), "NewRectangle getter must return a value copy.");
    }

    /// <summary>The owner, base, constructor, fields, properties and accessors match WPF 10.0.13.</summary>
    [Test]
    public void MetadataMatchesPinnedReferenceAndRuntimeShape()
    {
        var type = typeof(InkCanvasSelectionEditingEventArgs);
        Require(type.Assembly.GetName().Name == "PresentationFramework", "The physical owner must be PresentationFramework.");
        Require(type.FullName == "System.Windows.Controls.InkCanvasSelectionEditingEventArgs", "The full name must match.");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit), "The type flags must match.");
        Require(type.BaseType == typeof(CancelEventArgs), "The direct base type must match.");
        Require(!type.IsAbstract && !type.IsSealed && !type.IsGenericType, "The class must remain concrete, unsealed and non-generic.");
        Require(type.GetInterfaces().Length == 0, "The payload must not add interfaces.");
        Require(type.GetCustomAttributesData().Count == 0, "The payload must not gain custom attributes.");

        var constructors = type.GetConstructors(Declared);
        Require(constructors.Length == 1 && constructors[0] == Constructor, "Exactly one internal constructor is required.");
        Require(
            Constructor.Attributes == (MethodAttributes.Assembly | MethodAttributes.HideBySig |
                MethodAttributes.SpecialName | MethodAttributes.RTSpecialName),
            "Constructor flags must match.");
        Require(Constructor.MethodImplementationFlags == MethodImplAttributes.IL, "The constructor must remain IL implemented.");
        VerifyParameters(Constructor, [typeof(Rect), typeof(Rect)], ["oldRectangle", "newRectangle"]);

        var fields = type.GetFields(Declared);
        Require(fields.Length == 2, "Exactly two runtime storage fields are required.");
        VerifyField(fields[0], "_oldRectangle");
        VerifyField(fields[1], "_newRectangle");
        VerifyProperty(type, nameof(InkCanvasSelectionEditingEventArgs.OldRectangle), writable: false);
        VerifyProperty(type, nameof(InkCanvasSelectionEditingEventArgs.NewRectangle), writable: true);

        Require(type.GetProperties(Declared).Length == 2, "Only the two canonical properties may be declared.");
        Require(type.GetMethods(Declared).Length == 3, "Only the three canonical accessors may be declared.");
        Require(type.GetEvents(Declared).Length == 0, "No events may be introduced.");
        Require(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "No nested types may be introduced.");
        Require(type.TypeInitializer is null, "No static constructor may be introduced.");
    }

    /// <summary>The constructor and accessors retain the pinned runtime storage operations.</summary>
    [Test]
    public void CandidateIlPreservesCanonicalStorageOrder()
    {
        var storedFields = FieldOperations(Constructor, 0x7D);
        Require(storedFields.SequenceEqual(["_oldRectangle", "_newRectangle"]), "The constructor must store old then new rectangles.");

        var type = typeof(InkCanvasSelectionEditingEventArgs);
        var oldProperty = type.GetProperty(nameof(InkCanvasSelectionEditingEventArgs.OldRectangle), Declared)!;
        var newProperty = type.GetProperty(nameof(InkCanvasSelectionEditingEventArgs.NewRectangle), Declared)!;
        Require(FieldOperations(oldProperty.GetMethod!, 0x7B).SequenceEqual(["_oldRectangle"]), "OldRectangle must read its field.");
        Require(FieldOperations(newProperty.GetMethod!, 0x7B).SequenceEqual(["_newRectangle"]), "NewRectangle getter must read its field.");
        Require(FieldOperations(newProperty.SetMethod!, 0x7D).SequenceEqual(["_newRectangle"]), "NewRectangle setter must write its field.");
    }

    /// <summary>The companion typed delegate preserves invocation metadata, identity and multicast ordering.</summary>
    [Test]
    public void TypedDelegateMatchesAndPreservesIdentity()
    {
        var delegateType = typeof(InkCanvasSelectionEditingEventHandler);
        Require(delegateType.Assembly == typeof(InkCanvasSelectionEditingEventArgs).Assembly, "The delegate owner must match.");
        Require(delegateType.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed), "Delegate type flags must match.");
        Require(delegateType.BaseType == typeof(MulticastDelegate), "The direct delegate base must match.");
        Require(
            delegateType.GetInterfaces().Select(static item => item.FullName).Order().SequenceEqual(
                new[] { "System.ICloneable", "System.Runtime.Serialization.ISerializable" }.Order()),
            "The inherited delegate interfaces must match.");
        Require(delegateType.GetCustomAttributesData().Count == 0, "The delegate must not gain custom attributes.");
        VerifyDelegateMetadata(delegateType);

        var sender = new object();
        var value = Create(Rect.Empty, new(1, 2, 3, 4));
        var calls = new List<int>();
        InkCanvasSelectionEditingEventHandler first = (actualSender, actualValue) =>
        {
            Require(ReferenceEquals(actualSender, sender), "The sender reference must be preserved.");
            Require(ReferenceEquals(actualValue, value), "The payload reference must be preserved.");
            calls.Add(1);
        };
        InkCanvasSelectionEditingEventHandler second = (_, _) => calls.Add(2);
        var handler = first + second;

        handler(sender, value);
        Require(calls.SequenceEqual([1, 2]), "Multicast invocation order must be preserved.");

        calls.Clear();
        handler -= first;
        handler!(null!, null!);
        Require(calls.SequenceEqual([2]), "Delegate removal and oblivious null pass-through must work.");
    }

    private static InkCanvasSelectionEditingEventArgs Create(Rect oldRectangle, Rect newRectangle) =>
        (InkCanvasSelectionEditingEventArgs)Constructor.Invoke([oldRectangle, newRectangle]);

    private static void VerifyField(FieldInfo field, string name)
    {
        Require(field.Name == name && field.FieldType == typeof(Rect), $"{name} identity must match.");
        Require(field.Attributes == FieldAttributes.Private, $"{name} must remain mutable private storage.");
        Require(field.GetCustomAttributesData().Count == 0, $"{name} must not gain custom attributes.");
        Require(field.GetRequiredCustomModifiers().Length == 0, $"{name} must not gain required modifiers.");
        Require(field.GetOptionalCustomModifiers().Length == 0, $"{name} must not gain optional modifiers.");
    }

    private static void VerifyProperty(Type type, string name, bool writable)
    {
        var property = type.GetProperty(name, Declared)!;
        Require(property.PropertyType == typeof(Rect) && property.Attributes == PropertyAttributes.None, $"{name} property metadata must match.");
        Require(property.GetIndexParameters().Length == 0, $"{name} must not be indexed.");
        Require(property.GetCustomAttributesData().Count == 0, $"{name} must not gain custom attributes.");
        VerifyAccessor(property.GetMethod!, typeof(Rect), []);
        Require((property.SetMethod is not null) == writable, $"{name} mutability must match.");
        if (!writable)
        {
            return;
        }

        VerifyAccessor(property.SetMethod!, typeof(void), [typeof(Rect)]);
        Require(property.SetMethod!.GetParameters()[0].Name == "value", $"{name} setter parameter name must match.");
    }

    private static void VerifyAccessor(MethodInfo method, Type returnType, Type[] parameterTypes)
    {
        Require(
            method.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName),
            $"{method.Name} flags must match.");
        Require(method.MethodImplementationFlags == MethodImplAttributes.IL, $"{method.Name} must remain IL implemented.");
        Require(method.ReturnType == returnType, $"{method.Name} return type must match.");
        Require(method.GetParameters().Select(static item => item.ParameterType).SequenceEqual(parameterTypes), $"{method.Name} parameters must match.");
        Require(method.GetCustomAttributesData().Count == 0, $"{method.Name} must not gain custom attributes.");
    }

    private static void VerifyDelegateMetadata(Type delegateType)
    {
        var constructor = delegateType.GetConstructors(Declared).Single();
        VerifyParameters(constructor, [typeof(object), typeof(IntPtr)], ["object", "method"]);
        Require(constructor.IsPublic && constructor.MethodImplementationFlags == MethodImplAttributes.Runtime, "Delegate constructor metadata must match.");
        Require(constructor.GetMethodBody() is null, "The delegate constructor must be runtime implemented.");

        var methods = delegateType.GetMethods(Declared).OrderBy(static item => item.Name).ToArray();
        Require(methods.Select(static item => item.Name).SequenceEqual(["BeginInvoke", "EndInvoke", "Invoke"]), "Delegate method inventory must match.");
        foreach (var method in methods)
        {
            Require(method.MethodImplementationFlags == MethodImplAttributes.Runtime, $"{method.Name} must be runtime implemented.");
            Require(method.GetMethodBody() is null, $"{method.Name} must not contain IL.");
        }

        VerifyDelegateMethod(methods[2], typeof(void), [typeof(object), typeof(InkCanvasSelectionEditingEventArgs)], ["sender", "e"]);
        VerifyDelegateMethod(
            methods[0],
            typeof(IAsyncResult),
            [typeof(object), typeof(InkCanvasSelectionEditingEventArgs), typeof(AsyncCallback), typeof(object)],
            ["sender", "e", "callback", "object"]);
        VerifyDelegateMethod(methods[1], typeof(void), [typeof(IAsyncResult)], ["result"]);
    }

    private static void VerifyDelegateMethod(MethodInfo method, Type returnType, Type[] parameterTypes, string[] parameterNames)
    {
        Require(method.ReturnType == returnType, $"{method.Name} return type must match.");
        VerifyParameters(method, parameterTypes, parameterNames);
    }

    private static void VerifyParameters(MethodBase method, Type[] parameterTypes, string[] parameterNames)
    {
        var parameters = method.GetParameters();
        Require(parameters.Select(static item => item.ParameterType).SequenceEqual(parameterTypes), $"{method.Name} parameter types must match.");
        Require(parameters.Select(static item => item.Name).SequenceEqual(parameterNames), $"{method.Name} parameter names must match.");
        foreach (var parameter in parameters)
        {
            Require(parameter.Attributes == ParameterAttributes.None, $"{method.Name} parameter flags must match.");
            Require(parameter.GetCustomAttributesData().Count == 0, $"{method.Name} parameters must not gain custom attributes.");
        }
    }

    private static List<string> FieldOperations(MethodBase method, byte opcode)
    {
        var body = method.GetMethodBody()!.GetILAsByteArray()!;
        var result = new List<string>();
        for (var index = 0; index < body.Length;)
        {
            ushort value = body[index];
            index++;
            if (value == 0xFE)
            {
                value = (ushort)(0xFE00 | body[index]);
                index++;
            }

            var instruction = IlOpcodes[value];
            if (instruction.Value == opcode)
            {
                result.Add(method.Module.ResolveField(BitConverter.ToInt32(body, index))!.Name);
            }

            index += OperandSize(instruction.OperandType, body, index);
        }

        return result;
    }

    private static int OperandSize(OperandType type, byte[] body, int index) => type switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => sizeof(short),
        OperandType.InlineI8 or OperandType.InlineR => sizeof(long),
        OperandType.InlineSwitch => sizeof(int) * (1 + BitConverter.ToInt32(body, index)),
        _ => sizeof(int),
    };

    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace BitmapMetadataBlob.MetadataInspection;

/// <summary>Writes a deterministic, nonloading metadata and IL profile for BitmapMetadataBlob.</summary>
[SuppressMessage("Performance", "PSH1100", Justification = "This one-shot inspector favors a reviewable ordinal metadata profile.")]
[SuppressMessage("StyleSharp", "SST1449", Justification = "The inspector emits its retained metadata receipt to standard output.")]
[SuppressMessage("StyleSharp", "SST1471", Justification = "Nullable metadata byte values are defined by the compiler encoding.")]
[SuppressMessage("StyleSharp", "SST1523", Justification = "The ordinal profile remains linear so its emitted row order is directly reviewable.")]
[SuppressMessage("StyleSharp", "SST1202", Justification = "Internal probes follow the emitted profile so the command contract remains first in review order.")]
[SuppressMessage("Documentation", "SST1600", Justification = "Private helpers are described by their callers and deterministic output rows.")]
public static class Program
{
    /// <summary>The invalid command-line usage exit.</summary>
    private const int UsageErrorExitCode = 2;

    /// <summary>The selected physical TypeDef.</summary>
    private const string SelectedType = "System.Windows.Media.Imaging.BitmapMetadataBlob";

    /// <summary>The compiler nullable annotation attribute.</summary>
    private const string NullableAttribute = "System.Runtime.CompilerServices.NullableAttribute";

    /// <summary>The compiler nullable context attribute.</summary>
    private const string NullableContextAttribute = "System.Runtime.CompilerServices.NullableContextAttribute";

    /// <summary>Runs the metadata inspector.</summary>
    /// <param name="args">One physical assembly path.</param>
    /// <returns>Zero on success or two for invalid command-line usage.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Usage: MetadataInspector ASSEMBLY");
            return UsageErrorExitCode;
        }

        var path = Path.GetFullPath(args[0]);
        Console.WriteLine($"FILE {path}");
        Console.WriteLine($"SHA256 {Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant()}");
        using var assembly = AssemblyDefinition.ReadAssembly(path, new ReaderParameters { ReadingMode = ReadingMode.Immediate });
        var type = assembly.MainModule.GetType(SelectedType)
            ?? throw new InvalidOperationException($"Missing physical TypeDef: {SelectedType}");

        Console.WriteLine($"ASSEMBLY {assembly.Name.FullName}");
        Console.WriteLine($"PUBLIC_KEY {Hex(assembly.Name.PublicKey)}");
        Console.WriteLine($"PUBLIC_KEY_TOKEN {Hex(assembly.Name.PublicKeyToken)}");
        Console.WriteLine($"MVID {assembly.MainModule.Mvid:D}");
        Console.WriteLine($"TARGET_FRAMEWORK {TargetFramework(assembly)}");
        WriteAttributes("assembly", assembly);
        WriteAttributes("module", assembly.MainModule);

        Console.WriteLine(
            $"TYPE token=0x{type.MetadataToken.ToInt32():x8};name={type.FullName};attrs={(int)type.Attributes}[{type.Attributes}];" +
            $"base=[{DescribeType(type.BaseType)}];arity={type.GenericParameters.Count}");
        WriteAttributes("type", type);
        Console.WriteLine(
            $"COUNTS fields={type.Fields.Count};properties={type.Properties.Count};methods={type.Methods.Count};events={type.Events.Count};" +
            $"interfaces={type.Interfaces.Count};nested={type.NestedTypes.Count};" +
            $"method-impls={MethodImplCount(type)}");

        foreach (var field in type.Fields)
        {
            var nullability = Nullability(field.FieldType, field, 0, type, assembly.MainModule, assembly);
            var elementNullability = ElementNullability(field.FieldType, field, type, assembly.MainModule, assembly);
            Console.WriteLine(
                $"FIELD token=0x{field.MetadataToken.ToInt32():x8};name={field.Name};signature=[{DescribeType(field.FieldType)}];" +
                $"attrs={(int)field.Attributes}[{field.Attributes}];constant={field.HasConstant};" +
                $"default={DefaultValue(field.HasConstant, field.Constant)};init-only={field.IsInitOnly};static={field.IsStatic};" +
                $"nullability={nullability};element-nullability={elementNullability}");
            WriteAttributes($"field:{field.Name}", field);
        }

        foreach (var method in type.Methods)
        {
            var returnNullability = Nullability(method.ReturnType, method.MethodReturnType, 0, method, type, assembly.MainModule, assembly);
            var returnElementNullability = ElementNullability(method.ReturnType, method.MethodReturnType, method, type, assembly.MainModule, assembly);
            Console.WriteLine(
                $"METHOD token=0x{method.MetadataToken.ToInt32():x8};name={method.Name};return=[{DescribeType(method.ReturnType)}];" +
                $"attrs={(int)method.Attributes}[{method.Attributes}];impl={(int)method.ImplAttributes}[{method.ImplAttributes}];" +
                $"semantics={(int)method.SemanticsAttributes}[{method.SemanticsAttributes}];calling={method.CallingConvention};" +
                $"has-this={method.HasThis};explicit-this={method.ExplicitThis};arity={method.GenericParameters.Count};" +
                $"rva={method.RVA.ToString(CultureInfo.InvariantCulture)};" +
                $"return-attrs={(int)method.MethodReturnType.Attributes}[{method.MethodReturnType.Attributes}];" +
                $"return-constant={method.MethodReturnType.HasConstant};" +
                $"return-default={DefaultValue(method.MethodReturnType.HasConstant, method.MethodReturnType.Constant)};" +
                $"return-nullability={returnNullability};return-element-nullability={returnElementNullability};" +
                $"overrides={method.Overrides.Count}");
            WriteAttributes($"method:{method.Name}", method);
            WriteAttributes($"return:{method.Name}", method.MethodReturnType);

            foreach (var parameter in method.Parameters)
            {
                var nullability = Nullability(parameter.ParameterType, parameter, 0, method, type, assembly.MainModule, assembly);
                var elementNullability = ElementNullability(parameter.ParameterType, parameter, method, type, assembly.MainModule, assembly);
                Console.WriteLine(
                    $"PARAM method={method.Name};sequence={parameter.Index + 1};name={parameter.Name};" +
                    $"signature=[{DescribeType(parameter.ParameterType)}];attrs={(int)parameter.Attributes}[{parameter.Attributes}];" +
                    $"constant={parameter.HasConstant};default={DefaultValue(parameter.HasConstant, parameter.Constant)};" +
                    $"nullability={nullability};element-nullability={elementNullability}");
                WriteAttributes($"parameter:{method.Name}:{parameter.Index + 1}", parameter);
            }

            if (!method.HasBody)
            {
                Console.WriteLine($"BODY method={method.Name};present=false");
                continue;
            }

            Console.WriteLine(
                $"BODY method={method.Name};present=true;init-locals={method.Body.InitLocals};" +
                $"max-stack={method.Body.MaxStackSize};locals={method.Body.Variables.Count};" +
                $"handlers={method.Body.ExceptionHandlers.Count}");
            foreach (var instruction in method.Body.Instructions)
            {
                Console.WriteLine(
                    $"IL method={method.Name};offset=0x{instruction.Offset:x4};opcode={instruction.OpCode.Code};" +
                    $"operand=[{FormatOperand(instruction.Operand)}]");
            }
        }

        return 0;
    }

    /// <summary>Describes a signature type, its exact resolution scope, and modifier counts.</summary>
    /// <param name="type">The signature type.</param>
    /// <returns>A deterministic type description.</returns>
    public static string DescribeType(TypeReference? type)
    {
        if (type is null)
        {
            return "type=-;scope=-;required-modifiers=0;optional-modifiers=0";
        }

        var (required, optional) = ModifierCounts(type);
        var scope = NamedElement(type).Scope;
        return $"type={type.FullName};scope={Scope(scope)};required-modifiers={required};optional-modifiers={optional}";
    }

    /// <summary>Formats an IL operand without resolving or loading its owner assembly.</summary>
    /// <param name="operand">The Cecil instruction operand.</param>
    /// <returns>A deterministic symbolic operand.</returns>
    public static string FormatOperand(object? operand) => operand switch
    {
        null => "-",
        FieldReference field => $"field(type=[{DescribeType(field.FieldType)}];declaring=[{DescribeType(field.DeclaringType)}];name={field.Name})",
        MethodReference method => FormatMethod(method),
        TypeReference type => $"type([{DescribeType(type)}])",
        Instruction instruction => $"target(0x{instruction.Offset:x4})",
        Instruction[] targets => FormatTargets(targets),
        string value => $"string({Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(value)).ToLowerInvariant()})",
        IFormattable value => $"scalar({value.ToString(null, CultureInfo.InvariantCulture)})",
        _ => throw new InvalidDataException($"Unsupported IL operand type: {operand.GetType().FullName}"),
    };

    private static void WriteAttributes(string scope, ICustomAttributeProvider provider)
    {
        Console.WriteLine($"ATTRIBUTES scope={scope};count={provider.CustomAttributes.Count}");
        for (var index = 0; index < provider.CustomAttributes.Count; index++)
        {
            var attribute = provider.CustomAttributes[index];
            Console.WriteLine(
                $"ATTRIBUTE scope={scope};index={index + 1};type=[{DescribeType(attribute.AttributeType)}];" +
                $"blob={Convert.ToHexString(attribute.GetBlob()).ToLowerInvariant()}");
        }
    }

    internal static string TargetFramework(AssemblyDefinition assembly)
    {
        var attribute = FindAttribute(assembly, "System.Runtime.Versioning.TargetFrameworkAttribute");
        return attribute?.ConstructorArguments.Count == 1 && attribute.ConstructorArguments[0].Value is string value ? value : "-";
    }

    internal static string ElementNullability(
        TypeReference type,
        ICustomAttributeProvider provider,
        params ICustomAttributeProvider[] contexts)
    {
        var stripped = StripModifiers(type);
        return stripped is ArrayType array ? Nullability(array.ElementType, provider, 1, contexts) : "-";
    }

    internal static string Nullability(
        TypeReference type,
        ICustomAttributeProvider provider,
        int slot,
        params ICustomAttributeProvider[] contexts)
    {
        var stripped = StripModifiers(type);
        if (stripped.IsValueType)
        {
            return stripped.Namespace == "System" && stripped.Name.StartsWith("Nullable`", StringComparison.Ordinal) ? "Nullable" : "NotNull";
        }

        var flags = NullableFlags(provider);
        if (flags?.Length > 0)
        {
            return NullableState(flags[Math.Min(slot, flags.Length - 1)]);
        }

        var providerContext = NullableContext(provider);
        if (providerContext is not null)
        {
            return NullableState(providerContext.Value);
        }

        foreach (var context in contexts)
        {
            var contextFlag = NullableContext(context);
            if (contextFlag is not null)
            {
                return NullableState(contextFlag.Value);
            }
        }

        return "Unknown";
    }

    internal static byte[]? NullableFlags(ICustomAttributeProvider provider)
    {
        var attribute = FindAttribute(provider, NullableAttribute);
        return attribute is null || attribute.ConstructorArguments.Count != 1
            ? null
            : NullableValues(attribute.ConstructorArguments[0].Value);
    }

    internal static byte? NullableContext(ICustomAttributeProvider provider)
    {
        var attribute = FindAttribute(provider, NullableContextAttribute);
        return attribute?.ConstructorArguments.Count == 1 && attribute.ConstructorArguments[0].Value is byte value ? value : null;
    }

    internal static string NullableState(byte value) => value switch
    {
        1 => "NotNull",
        2 => "Nullable",
        _ => "Unknown",
    };

    internal static (int Required, int Optional) ModifierCounts(TypeReference type)
    {
        var required = 0;
        var optional = 0;
        for (var current = type; current is TypeSpecification specification; current = specification.ElementType)
        {
            required += current is RequiredModifierType ? 1 : 0;
            optional += current is OptionalModifierType ? 1 : 0;
        }

        return (required, optional);
    }

    internal static TypeReference StripModifiers(TypeReference type)
    {
        while (type is RequiredModifierType or OptionalModifierType)
        {
            type = ((TypeSpecification)type).ElementType;
        }

        return type;
    }

    internal static TypeReference NamedElement(TypeReference type)
    {
        while (type is TypeSpecification specification)
        {
            type = specification.ElementType;
        }

        return type;
    }

    internal static string Scope(IMetadataScope? scope) => scope switch
    {
        null => "-",
        AssemblyNameReference assembly => $"AssemblyRef:{assembly.FullName}",
        ModuleDefinition module => $"ModuleDef:{module.Name}",
        ModuleReference module => $"ModuleRef:{module.Name}",
        _ => $"{scope.MetadataScopeType}:{scope.Name}",
    };

    internal static string DefaultValue(bool hasConstant, object? value)
    {
        if (!hasConstant)
        {
            return "-";
        }

        return value is null ? "null" : Convert.ToString(value, CultureInfo.InvariantCulture)!;
    }

    internal static string Hex(byte[]? value) => Convert.ToHexString(value ?? []).ToLowerInvariant();

    private static int MethodImplCount(TypeDefinition type)
    {
        var count = 0;
        foreach (var method in type.Methods)
        {
            count += method.Overrides.Count;
        }

        return count;
    }

    private static string FormatMethod(MethodReference method)
    {
        var parameters = new string[method.Parameters.Count];
        for (var index = 0; index < parameters.Length; index++)
        {
            parameters[index] = DescribeType(method.Parameters[index].ParameterType);
        }

        return $"method(return=[{DescribeType(method.ReturnType)}];declaring=[{DescribeType(method.DeclaringType)}];" +
            $"name={method.Name};parameters={method.Parameters.Count}[{string.Join("|", parameters)}])";
    }

    private static string FormatTargets(Instruction[] targets)
    {
        var offsets = new string[targets.Length];
        for (var index = 0; index < offsets.Length; index++)
        {
            offsets[index] = $"0x{targets[index].Offset:x4}";
        }

        return $"targets({string.Join(",", offsets)})";
    }

    private static CustomAttribute? FindAttribute(ICustomAttributeProvider provider, string fullName)
    {
        foreach (var attribute in provider.CustomAttributes)
        {
            if (string.Equals(attribute.AttributeType.FullName, fullName, StringComparison.Ordinal))
            {
                return attribute;
            }
        }

        return null;
    }

    internal static byte[]? NullableValues(object? value)
    {
        if (value is byte single)
        {
            return [single];
        }

        if (value is not CustomAttributeArgument[] arguments)
        {
            return null;
        }

        var result = new byte[arguments.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = Convert.ToByte(arguments[index].Value, CultureInfo.InvariantCulture);
        }

        return result;
    }
}

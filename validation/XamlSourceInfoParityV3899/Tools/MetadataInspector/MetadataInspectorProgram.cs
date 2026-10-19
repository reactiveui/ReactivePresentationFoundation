// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using Mono.Cecil;

namespace XamlSourceInfoParityV3899.Metadata;

/// <summary>Writes raw selected metadata and resolved symbolic IL without execution-loading the actor.</summary>
public static class MetadataInspectorProgram
{
    /// <summary>The exit code used for an invalid command invocation.</summary>
    private const int InvalidArgumentsExitCode = 2;

    /// <summary>The prefix for member-level custom attribute rows.</summary>
    private const string AttributePrefix = "  ATTRIBUTE";

    /// <summary>The exact metadata type selected for inspection.</summary>
    private const string SelectedType = "System.Windows.Diagnostics.XamlSourceInfo";

    /// <summary>Inspects one REF, runtime, candidate, or package assembly into a new receipt.</summary>
    /// <param name="args">Profile label, assembly path, and new receipt path.</param>
    /// <returns>Zero on success, or two for invalid command syntax.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            return InvalidArgumentsExitCode;
        }

        Inspect(args[0], args[1], args[2]);
        return 0;
    }

    /// <summary>Exercises the exact symbolic operand formatter for retained tool self-tests.</summary>
    /// <param name="operand">A decoded Cecil operand.</param>
    /// <returns>The stable symbolic representation.</returns>
    public static string FormatOperandForSelfTest(object? operand) => FormatOperand(operand);

    /// <summary>Reads one assembly and writes its selected metadata receipt.</summary>
    /// <param name="profile">The evidence profile label.</param>
    /// <param name="assemblyPath">The assembly to inspect.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    private static void Inspect(string profile, string assemblyPath, string receiptPath)
    {
        using var assembly = AssemblyDefinition.ReadAssembly(
            assemblyPath,
            new ReaderParameters { ReadingMode = ReadingMode.Immediate, InMemory = true });
        var type = assembly.MainModule.GetType(SelectedType)
            ?? throw new InvalidOperationException($"Missing type: {SelectedType}");
        using var writer = new StreamWriter(
            new FileStream(receiptPath, FileMode.CreateNew, FileAccess.Write, FileShare.None));

        WriteAssembly(writer, profile, assembly);
        WriteType(writer, type);
    }

    /// <summary>Writes deterministic assembly-level identity and resource rows.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="profile">The evidence profile label.</param>
    /// <param name="assembly">The metadata-only assembly model.</param>
    private static void WriteAssembly(TextWriter writer, string profile, AssemblyDefinition assembly)
    {
        writer.WriteLine($"PROFILE {profile}");
        writer.WriteLine($"ASSEMBLY {assembly.Name.FullName}");
        writer.WriteLine($"PUBLIC_KEY {Convert.ToHexString(assembly.Name.PublicKey)}");
        writer.WriteLine($"PUBLIC_KEY_TOKEN {Convert.ToHexString(assembly.Name.PublicKeyToken)}");
        writer.WriteLine($"MVID {assembly.MainModule.Mvid:D}");
        writer.WriteLine($"MODULE_KIND {assembly.MainModule.Kind}");

        var resources = new List<Resource>(assembly.MainModule.Resources);
        resources.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
        foreach (var resource in resources)
        {
            writer.WriteLine(
                $"RESOURCE {resource.Name} TYPE {resource.ResourceType} " +
                $"ATTRS {(int)resource.Attributes} [{resource.Attributes}]");
        }
    }

    /// <summary>Writes exact type, member, parameter, attribute, and symbolic body rows.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="type">The selected type.</param>
    private static void WriteType(TextWriter writer, TypeDefinition type)
    {
        writer.WriteLine(
            $"TYPE {type.FullName} ATTRS {(int)type.Attributes} [{type.Attributes}] " +
            $"BASE {Scope(type.BaseType)}:{type.BaseType.FullName} ARITY {type.GenericParameters.Count}");
        WriteAttributes(writer, "TYPE_ATTRIBUTE", type.CustomAttributes);
        foreach (var implementation in type.Interfaces)
        {
            writer.WriteLine($"INTERFACE {Scope(implementation.InterfaceType)}:{implementation.InterfaceType.FullName}");
        }

        WriteFields(writer, type);
        WriteProperties(writer, type);
        WriteMethods(writer, type);
        writer.WriteLine(
            $"COUNTS fields={type.Fields.Count} properties={type.Properties.Count} " +
            $"methods={type.Methods.Count} events={type.Events.Count} " +
            $"interfaces={type.Interfaces.Count} nested={type.NestedTypes.Count}");
        writer.WriteLine("BOUNDARY metadata-only; Mono.Cecil read the PE without execution-loading it");
    }

    /// <summary>Writes fields in metadata order.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="type">The selected type.</param>
    private static void WriteFields(TextWriter writer, TypeDefinition type)
    {
        foreach (var field in type.Fields)
        {
            writer.WriteLine(
                $"FIELD {field.Name} TYPE {Scope(field.FieldType)}:{field.FieldType.FullName} " +
                $"ATTRS {(int)field.Attributes} [{field.Attributes}] CONSTANT {field.HasConstant}");
            WriteAttributes(writer, AttributePrefix, field.CustomAttributes);
        }
    }

    /// <summary>Writes properties in metadata order.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="type">The selected type.</param>
    private static void WriteProperties(TextWriter writer, TypeDefinition type)
    {
        foreach (var property in type.Properties)
        {
            writer.WriteLine(
                $"PROPERTY {property.Name} TYPE {Scope(property.PropertyType)}:{property.PropertyType.FullName} " +
                $"ATTRS {(int)property.Attributes} [{property.Attributes}] " +
                $"GET {property.GetMethod?.Name ?? "-"} SET {property.SetMethod?.Name ?? "-"}");
            WriteAttributes(writer, AttributePrefix, property.CustomAttributes);
        }
    }

    /// <summary>Writes methods, parameters, and symbolic IL in metadata order.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="type">The selected type.</param>
    private static void WriteMethods(TextWriter writer, TypeDefinition type)
    {
        foreach (var method in type.Methods)
        {
            WriteMethodHeader(writer, method);
            WriteAttributes(writer, AttributePrefix, method.CustomAttributes);
            WriteAttributes(writer, "  RETURN_ATTRIBUTE", method.MethodReturnType.CustomAttributes);
            WriteParameters(writer, method);
            WriteBody(writer, method);
        }
    }

    /// <summary>Writes one method signature and flag row.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="method">The selected method.</param>
    private static void WriteMethodHeader(TextWriter writer, MethodDefinition method)
    {
        writer.Write($"METHOD {method.Name} RETURN {Scope(method.ReturnType)}:{method.ReturnType.FullName} ");
        writer.Write($"ATTRS {(int)method.Attributes} [{method.Attributes}] ");
        writer.Write($"IMPL {(int)method.ImplAttributes} [{method.ImplAttributes}] ");
        writer.Write($"SEMANTICS {(int)method.SemanticsAttributes} [{method.SemanticsAttributes}] ");
        writer.WriteLine(
            $"CALLING {method.CallingConvention} HAS_THIS {method.HasThis} " +
            $"EXPLICIT_THIS {method.ExplicitThis} ARITY {method.GenericParameters.Count}");
    }

    /// <summary>Writes method parameters and their custom attributes.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="method">The selected method.</param>
    private static void WriteParameters(TextWriter writer, MethodDefinition method)
    {
        foreach (var parameter in method.Parameters)
        {
            writer.Write(
                $"  PARAM {parameter.Index + 1} {parameter.Name} " +
                $"TYPE {Scope(parameter.ParameterType)}:{parameter.ParameterType.FullName} ");
            writer.WriteLine(
                $"ATTRS {(int)parameter.Attributes} [{parameter.Attributes}] CONSTANT {parameter.HasConstant}");
            WriteAttributes(writer, "    ATTRIBUTE", parameter.CustomAttributes);
        }
    }

    /// <summary>Writes a method's resolved symbolic instruction stream.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="method">The selected method.</param>
    private static void WriteBody(TextWriter writer, MethodDefinition method)
    {
        if (!method.HasBody)
        {
            writer.WriteLine("  BODY -");
            return;
        }

        foreach (var instruction in method.Body.Instructions)
        {
            writer.WriteLine($"  IL {instruction.OpCode.Code} {FormatOperand(instruction.Operand)}".TrimEnd());
        }
    }

    /// <summary>Returns the stable metadata scope name for a type.</summary>
    /// <param name="type">The metadata type reference.</param>
    /// <returns>The exact scope name.</returns>
    private static string Scope(TypeReference type) => type.Scope.Name;

    /// <summary>Formats one decoded Cecil operand without execution-loading it.</summary>
    /// <param name="operand">The decoded operand.</param>
    /// <returns>The stable symbolic operand.</returns>
    private static string FormatOperand(object? operand) => operand switch
    {
        null => string.Empty,
        FieldReference field =>
            $"FIELD:{field.DeclaringType.FullName}::{field.Name}:{field.FieldType.FullName}",
        MethodReference method =>
            $"METHOD:{method.DeclaringType.FullName}::{method.Name}({FormatParameters(method)}):" +
            method.ReturnType.FullName,
        IConvertible value => Convert.ToString(value, CultureInfo.InvariantCulture)!,
        _ => throw new InvalidOperationException($"Unsupported IL operand: {operand.GetType().FullName}"),
    };

    /// <summary>Formats an ordered method parameter type list.</summary>
    /// <param name="method">The method reference.</param>
    /// <returns>A comma-separated parameter type list.</returns>
    private static string FormatParameters(MethodReference method)
    {
        var values = new List<string>();
        foreach (var parameter in method.Parameters)
        {
            values.Add(parameter.ParameterType.FullName);
        }

        return string.Join(",", values);
    }

    /// <summary>Writes raw blobs and decoded custom attribute values.</summary>
    /// <param name="writer">The receipt writer.</param>
    /// <param name="prefix">The row prefix.</param>
    /// <param name="attributes">The ordered custom attributes.</param>
    private static void WriteAttributes(
        TextWriter writer,
        string prefix,
        IEnumerable<CustomAttribute> attributes)
    {
        foreach (var attribute in attributes)
        {
            writer.Write($"{prefix} {attribute.AttributeType.FullName} ");
            writer.Write($"BLOB[{Convert.ToHexString(attribute.GetBlob())}] ");
            writer.Write($"CTOR[{FormatConstructorArguments(attribute)}] ");
            writer.Write($"FIELDS[{FormatNamedArguments(attribute.Fields)}] ");
            writer.WriteLine($"PROPERTIES[{FormatNamedArguments(attribute.Properties)}]");
        }
    }

    /// <summary>Formats ordered custom attribute constructor arguments.</summary>
    /// <param name="attribute">The custom attribute.</param>
    /// <returns>The ordered constructor argument representation.</returns>
    private static string FormatConstructorArguments(CustomAttribute attribute)
    {
        var values = new List<string>();
        foreach (var value in attribute.ConstructorArguments)
        {
            values.Add($"{value.Type.FullName}={value.Value}");
        }

        return string.Join(",", values);
    }

    /// <summary>Formats ordered named custom attribute arguments.</summary>
    /// <param name="arguments">The named arguments.</param>
    /// <returns>The ordered named argument representation.</returns>
    private static string FormatNamedArguments(IEnumerable<CustomAttributeNamedArgument> arguments)
    {
        var values = new List<string>();
        foreach (var value in arguments)
        {
            values.Add($"{value.Name}={value.Argument.Value}");
        }

        return string.Join(",", values);
    }
}

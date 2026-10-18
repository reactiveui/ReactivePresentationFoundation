using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: MetadataTool ASSEMBLY TYPE");
    return 2;
}

using var assembly = AssemblyDefinition.ReadAssembly(args[0]);
var type = assembly.MainModule.GetType(args[1]) ?? throw new InvalidOperationException($"Missing type: {args[1]}");
Console.WriteLine($"ASSEMBLY {assembly.Name}");
Console.WriteLine($"MVID {assembly.MainModule.Mvid:D}");
Console.WriteLine($"TYPE {type.FullName} ATTRS {type.Attributes} BASE {type.BaseType?.FullName}");
WriteAttributes("TYPE_ATTRIBUTE", type.CustomAttributes);

foreach (var field in type.Fields.OrderBy(value => value.MetadataToken.ToInt32()))
{
    Console.WriteLine($"FIELD {field.Name} TYPE {field.FieldType.FullName} ATTRS {field.Attributes}");
    WriteAttributes("  ATTRIBUTE", field.CustomAttributes);
}

foreach (var property in type.Properties.OrderBy(value => value.MetadataToken.ToInt32()))
{
    Console.WriteLine($"PROPERTY {property.Name} TYPE {property.PropertyType.FullName} ATTRS {property.Attributes} GET {property.GetMethod?.Name ?? "-"} SET {property.SetMethod?.Name ?? "-"}");
    WriteAttributes("  ATTRIBUTE", property.CustomAttributes);
}

foreach (var method in type.Methods.OrderBy(value => value.MetadataToken.ToInt32()))
{
    Console.WriteLine($"METHOD {method.Name} RETURN {method.ReturnType.FullName} ATTRS {method.Attributes} IMPL {method.ImplAttributes}");
    WriteAttributes("  ATTRIBUTE", method.CustomAttributes);
    foreach (var parameter in method.Parameters)
    {
        Console.WriteLine($"  PARAM {parameter.Index + 1} {parameter.Name} TYPE {parameter.ParameterType.FullName} ATTRS {parameter.Attributes} CONSTANT {parameter.HasConstant}");
        WriteAttributes("    ATTRIBUTE", parameter.CustomAttributes);
    }

    if (!method.HasBody)
    {
        Console.WriteLine("  BODY -");
        continue;
    }

    foreach (var instruction in method.Body.Instructions)
    {
        var operand = instruction.Operand switch
        {
            null => string.Empty,
            FieldReference field => field.FullName,
            MethodReference called => called.FullName,
            ParameterDefinition parameter => $"PARAM:{parameter.Index + 1}:{parameter.Name}",
            VariableDefinition variable => $"LOCAL:{variable.Index}:{variable.VariableType.FullName}",
            Instruction target => $"TARGET:{target.Offset}",
            Instruction[] targets => string.Join(",", targets.Select(target => $"TARGET:{target.Offset}")),
            _ => instruction.Operand.ToString() ?? string.Empty,
        };
        Console.WriteLine($"  IL {instruction.OpCode.Code} {operand}".TrimEnd());
    }
}

Console.WriteLine($"COUNTS fields={type.Fields.Count} properties={type.Properties.Count} methods={type.Methods.Count} events={type.Events.Count} interfaces={type.Interfaces.Count} nested={type.NestedTypes.Count}");
return 0;

static void WriteAttributes(string prefix, IEnumerable<CustomAttribute> attributes)
{
    foreach (var attribute in attributes)
    {
        var constructorArguments = string.Join(",", attribute.ConstructorArguments.Select(value => $"{value.Type.FullName}={value.Value}"));
        var fields = string.Join(",", attribute.Fields.Select(value => $"{value.Name}={value.Argument.Value}"));
        var properties = string.Join(",", attribute.Properties.Select(value => $"{value.Name}={value.Argument.Value}"));
        Console.WriteLine($"{prefix} {attribute.AttributeType.FullName} BLOB[{Convert.ToHexString(attribute.GetBlob())}] CTOR[{constructorArguments}] FIELDS[{fields}] PROPERTIES[{properties}]");
    }
}

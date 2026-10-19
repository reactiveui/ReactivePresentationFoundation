// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Immutable;
using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Resources;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace DataFormatParity;

/// <summary>Nonloading validator for the DataFormat assembly, resources, and package.</summary>
public static class Program
{
    private const string DataFormatType = "System.Windows.DataFormat";
    private const string ResourceHelperType = "System.Windows.DataFormatResources";
    private const string ResourceName = "System.Windows.DataFormatResources.resources";
    private const string MetadataContractHash = "ecd32f376feef563109a9c1406de996474069356c21b26be7c32e34a23b7045d";
    private const string IlContractHash = "6fc38cc169c32a29aba862d5b59da39a1f05b6a6befa5af2d8ca4dbfb8454066";
    private const string ResourceContractHash = "1a2bf7b41fe04b1eaa1928332e3ffc4bba58f2b0d9482b2d2842c048ed132a72";
    private static readonly string[] Tfms = ["net8.0", "net9.0", "net10.0", "net11.0"];
    private static readonly string[] Cultures = ["cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant"];
    private static readonly HashSet<OperandType> AllowedOperands =
    [
        OperandType.InlineNone,
        OperandType.ShortInlineBrTarget,
        OperandType.InlineString,
        OperandType.InlineField,
        OperandType.InlineMethod,
        OperandType.InlineType,
        OperandType.InlineTok,
    ];
    private static readonly IReadOnlyDictionary<short, OpCode> OpCodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.FieldType == typeof(OpCode))
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(opcode => opcode.Value);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Runs the command-line validator.</summary>
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>Runs a validator command with injectable output streams for self-tests.</summary>
    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        try
        {
            if (args.Length == 0)
            {
                throw new UsageException();
            }

            switch (args[0])
            {
                case "metadata" when args.Length == 6:
                    WriteMetadataCommand(args[1], args[2], args[3], args[4], args[5]);
                    break;
                case "resources" when args.Length == 5:
                    WriteResourcesCommand(args[1], args[2], args[3], args[4]);
                    break;
                case "package" when args.Length == 6:
                    WritePackageCommand(args[1], args[2], args[3], args[4], args[5]);
                    break;
                case "compare" when args.Length == 4:
                    WriteComparisonCommand(args[1], args[2], args[3]);
                    break;
                default:
                    throw new UsageException();
            }

            stdout.WriteLine($"PASS {args[0]}");
            return 0;
        }
        catch (ContractException exception)
        {
            stderr.WriteLine($"CONTRACT: {exception.Message}");
            return 1;
        }
        catch (UsageException)
        {
            stderr.WriteLine("Usage: DataFormatValidator metadata <ref|runtime|candidate> <assembly.dll> <expected-raw.tsv> <expected-il.md> <new-receipt.json>");
            stderr.WriteLine("       DataFormatValidator resources <main.dll> <satellite-root> <resource-values.tsv> <new-receipt.json>");
            stderr.WriteLine("       DataFormatValidator package <candidate.nupkg> <candidate-version> <expected-raw.tsv> <resource-values.tsv> <new-output-directory>");
            stderr.WriteLine("       DataFormatValidator compare <left-receipt.json> <right-receipt.json> <new-receipt.json>");
            return 2;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or BadImageFormatException or ArgumentException or JsonException or InvalidOperationException)
        {
            stderr.WriteLine($"INPUT: {exception.Message}");
            return 2;
        }
    }

    private static void WriteMetadataCommand(string profile, string assemblyPath, string metadataContract, string ilContract, string outputPath)
    {
        Require(profile is "ref" or "runtime" or "candidate", $"Unknown metadata profile '{profile}'.");
        RequireContractFile(metadataContract, MetadataContractHash, "metadata");
        RequireContractFile(ilContract, IlContractHash, "symbolic IL");
        var receipt = InspectMetadata(profile, profile, assemblyPath);
        WriteCreateNew(outputPath, receipt);
    }

    private static void WriteResourcesCommand(string mainPath, string satelliteRoot, string valuesPath, string outputPath)
    {
        var expected = ReadResourceValues(valuesPath);
        var receipt = InspectResources(mainPath, satelliteRoot, expected);
        WriteCreateNew(outputPath, receipt);
    }

    private static void WritePackageCommand(string packagePath, string candidateVersion, string metadataContract, string valuesPath, string outputDirectory)
    {
        RequireContractFile(metadataContract, MetadataContractHash, "metadata");
        var expectedResources = ReadResourceValues(valuesPath);
        var fullOutput = Path.GetFullPath(outputDirectory);
        if (Directory.Exists(fullOutput) | File.Exists(fullOutput))
        {
            throw new IOException($"Output collision: {fullOutput}");
        }

        var parent = Path.GetDirectoryName(fullOutput)!;
        Directory.CreateDirectory(parent);
        var temporary = Path.Combine(parent, $".{Path.GetFileName(fullOutput)}.tmp-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporary);
        try
        {
            var package = InspectAndExtractPackage(packagePath, candidateVersion, temporary);
            foreach (var tfm in Tfms)
            {
                var root = Path.Combine(temporary, "extracted", "lib", tfm);
                var assembly = Path.Combine(root, "PresentationCore.dll");
                var metadata = InspectMetadata("candidate", tfm, assembly);
                var resources = InspectResources(assembly, root, expectedResources);
                metadata.Resources = resources.Resources;
                metadata.Contract = BuildMetadataContract(metadata);
                WriteCreateNew(Path.Combine(temporary, $"metadata-{tfm}.json"), metadata);
            }

            WriteCreateNew(Path.Combine(temporary, "package.json"), package);
            Directory.Move(temporary, fullOutput);
        }
        catch
        {
            Directory.Delete(temporary, true);
            throw;
        }
    }

    private static void WriteComparisonCommand(string leftPath, string rightPath, string outputPath)
    {
        var left = ReadReceipt<MetadataReceipt>(leftPath, "metadata");
        var right = ReadReceipt<MetadataReceipt>(rightPath, "metadata");
        Require(left.Contract == right.Contract, "Normalized metadata/resource contract mismatch.");
        var receipt = new ComparisonReceipt
        {
            Kind = "comparison",
            LeftSha256 = HashFile(leftPath),
            RightSha256 = HashFile(rightPath),
            ContractSha256 = HashText(left.Contract),
        };
        WriteCreateNew(outputPath, receipt);
    }

    private static MetadataReceipt InspectMetadata(string profile, string actor, string assemblyPath)
    {
        var fullPath = Path.GetFullPath(assemblyPath);
        using var stream = File.OpenRead(fullPath);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata)
        {
            throw new BadImageFormatException($"No managed metadata: {fullPath}");
        }

        var metadata = pe.GetMetadataReader();
        var selected = metadata.TypeDefinitions
            .Select(handle => (Handle: handle, Type: metadata.GetTypeDefinition(handle)))
            .Where(row => FullName(metadata, row.Type) == DataFormatType)
            .ToArray();
        Require(selected.Length == 1, $"Expected exactly one {DataFormatType} TypeDef; observed {selected.Length}.");
        var row = selected[0];
        var provider = new TypeProvider(metadata);
        var type = row.Type;
        provider.SelfCheck(type.GetMethods().First());
        var fields = type.GetFields().Select(handle => ReadField(metadata, provider, handle)).OrderBy(item => item.Name, StringComparer.Ordinal).ToArray();
        var properties = type.GetProperties().Select(handle => ReadProperty(metadata, provider, handle)).OrderBy(item => item.Name, StringComparer.Ordinal).ToArray();
        var methods = type.GetMethods().Select(handle => ReadMethod(pe, metadata, provider, handle)).OrderBy(item => item.Name, StringComparer.Ordinal).ToArray();
        var interfaces = type.GetInterfaceImplementations().Select(handle => provider.Type(metadata.GetInterfaceImplementation(handle).Interface)).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        var methodImpls = type.GetMethodImplementations().Select(handle =>
        {
            var implementation = metadata.GetMethodImplementation(handle);
            return $"{provider.Member(implementation.MethodBody)}=>{provider.Member(implementation.MethodDeclaration)}";
        }).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        var assembly = metadata.GetAssemblyDefinition();
        var receipt = new MetadataReceipt
        {
            Kind = "metadata",
            Profile = profile,
            Actor = actor,
            File = fullPath,
            Sha256 = HashFile(fullPath),
            Assembly = $"{metadata.GetString(assembly.Name)}|{assembly.Version}|{AssemblyCulture(metadata, assembly)}|{Convert.ToHexStringLower(metadata.GetBlobBytes(assembly.PublicKey))}|{(int)assembly.Flags}",
            Mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString("D"),
            Type = $"{FullName(metadata, type)}|{(int)type.Attributes}|{provider.Type(type.BaseType)}|{type.GetGenericParameters().Count}",
            Counts = $"fields={fields.Length};properties={properties.Length};methods={methods.Length};interfaces={interfaces.Length};methodimpls={methodImpls.Length};events={type.GetEvents().Count};nested={type.GetNestedTypes().Count()}",
            Fields = fields,
            Properties = properties,
            Methods = methods,
            Interfaces = interfaces,
            MethodImpls = methodImpls,
        };
        ValidateMetadata(profile, metadata, receipt);
        if (profile == "candidate")
        {
            receipt.Helper = ReadAndValidateHelper(pe, metadata, provider);
        }

        receipt.Contract = BuildMetadataContract(receipt);
        return receipt;
    }

    private static MemberReceipt ReadField(MetadataReader metadata, TypeProvider provider, FieldDefinitionHandle handle)
    {
        var field = metadata.GetFieldDefinition(handle);
        return new MemberReceipt
        {
            Name = metadata.GetString(field.Name),
            Flags = (int)field.Attributes,
            Signature = field.DecodeSignature(provider, null),
            Attributes = ReadAttributes(metadata, field.GetCustomAttributes()),
        };
    }

    private static MemberReceipt ReadProperty(MetadataReader metadata, TypeProvider provider, PropertyDefinitionHandle handle)
    {
        var property = metadata.GetPropertyDefinition(handle);
        var accessors = property.GetAccessors();
        Require(!accessors.Getter.IsNil, $"Property {metadata.GetString(property.Name)} has no getter.");
        var getter = metadata.GetMethodDefinition(accessors.Getter);
        return new MemberReceipt
        {
            Name = metadata.GetString(property.Name),
            Flags = (int)property.Attributes,
            Signature = Signature(property.DecodeSignature(provider, null)),
            GetterFlags = (int)getter.Attributes,
            Setter = !accessors.Setter.IsNil,
            Attributes = ReadAttributes(metadata, property.GetCustomAttributes()),
        };
    }

    private static MemberReceipt ReadMethod(PEReader pe, MetadataReader metadata, TypeProvider provider, MethodDefinitionHandle handle)
    {
        var method = metadata.GetMethodDefinition(handle);
        var parameters = method.GetParameters().Select(parameterHandle =>
        {
            var parameter = metadata.GetParameter(parameterHandle);
            Require(parameter.GetDefaultValue().IsNil, $"Parameter {metadata.GetString(parameter.Name)} has a default value.");
            return $"{parameter.SequenceNumber}:{metadata.GetString(parameter.Name)}:{(int)parameter.Attributes}:-";
        }).ToArray();
        return new MemberReceipt
        {
            Name = metadata.GetString(method.Name),
            Flags = (int)method.Attributes,
            ImplFlags = (int)method.ImplAttributes,
            Signature = Signature(method.DecodeSignature(provider, null)),
            Parameters = parameters,
            Attributes = ReadAttributes(metadata, method.GetCustomAttributes()),
            Body = ReadRequiredBody(pe, method, metadata, provider),
        };
    }

    private static HelperReceipt ReadAndValidateHelper(PEReader pe, MetadataReader metadata, TypeProvider provider)
    {
        var selected = metadata.TypeDefinitions
            .Select(handle => metadata.GetTypeDefinition(handle))
            .Where(type => FullName(metadata, type) == ResourceHelperType)
            .ToArray();
        Require(selected.Length == 1, $"Expected exactly one {ResourceHelperType} TypeDef; observed {selected.Length}.");
        var helper = selected[0];
        var fields = helper.GetFields().Select(handle => ReadField(metadata, provider, handle)).ToArray();
        var properties = helper.GetProperties().Select(handle => ReadProperty(metadata, provider, handle)).ToArray();
        var methods = helper.GetMethods().Select(handle => ReadMethod(pe, metadata, provider, handle)).OrderBy(value => value.Name, StringComparer.Ordinal).ToArray();
        var requiredFlags = TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit;
        Require(helper.Attributes == requiredFlags, $"Resource helper flags {(int)helper.Attributes}; expected {(int)requiredFlags}.");
        Require(fields.Length == 1, "Resource helper field count mismatch.");
        Require((fields[0].Flags == 49) & (fields[0].Signature == "System.Resources.ResourceManager"), "Resource helper field profile mismatch.");
        Require(properties.Length == 1, "Resource helper property count mismatch.");
        Require((properties[0].Name == "DataObject_EmptyFormatNotAllowed") & (properties[0].GetterFlags == 2195), "Resource helper property profile mismatch.");
        Require(methods.Length == 2, "Resource helper method count mismatch.");
        Require(methods.All(method => (method.Flags & 7) < 4), "Resource helper callable surface mismatch.");
        var initializer = methods.Single(method => method.Name == ".cctor");
        var getter = methods.Single(method => method.Name == "get_DataObject_EmptyFormatNotAllowed");
        Require(ContainsInOrder(initializer.Body, "ldtoken System.Windows.DataFormatResources", "System.Type::GetTypeFromHandle", "System.Resources.ResourceManager::.ctor", "stsfld System.Windows.DataFormatResources::_resources", "ret"), "Resource helper initializer symbolic IL mismatch.");
        Require(ContainsInOrder(getter.Body, "ldsfld System.Windows.DataFormatResources::_resources", "string:DataObject_EmptyFormatNotAllowed", "System.Globalization.CultureInfo::get_CurrentUICulture", "System.Resources.ResourceManager::GetString", "ret"), "Resource helper getter symbolic IL mismatch.");
        return new HelperReceipt
        {
            TypeFlags = (int)helper.Attributes,
            Fields = fields,
            Properties = properties,
            Methods = methods,
        };
    }

    private static void ValidateMetadata(string profile, MetadataReader metadata, MetadataReceipt receipt)
    {
        Require(receipt.Assembly.StartsWith("PresentationCore|10.0.0.0|neutral|0024000004800000940000000602000000240000525341310004000001000100b5fc90e7027f67871e773a8fde8938c81dd402ba65b9201d60593e96c492651e889cc13f1415ebb53fac1131ae0bd333c5ee6021672d9718ea31a8aebd0da0072f25d87dba6fc90ffd598ed4da35e44c398c454307e8e33b8426143daec9f596836f97c8f74750e5975c64e2189f45def46b2a2b1247adc3652bf5c308055da9|1", StringComparison.Ordinal), "Assembly identity/public key mismatch.");
        Require(receipt.Type == "System.Windows.DataFormat|1048833|System.Object|0", "DataFormat owner/base/flags/arity mismatch.");
        Require(receipt.Properties.Length == 2, "DataFormat property count mismatch.");
        var id = receipt.Properties.SingleOrDefault(property => property.Name == "Id");
        var name = receipt.Properties.SingleOrDefault(property => property.Name == "Name");
        Require(id is not null, "Id property missing.");
        Require((id!.Flags == 0) & (id.Signature == "System.Int32()") & !id.Setter, "Id property signature mismatch.");
        Require(name is not null, "Name property missing.");
        Require((name!.Flags == 0) & (name.Signature == "System.String()") & !name.Setter, "Name property signature mismatch.");
        var constructor = receipt.Methods.SingleOrDefault(method => method.Name == ".ctor");
        Require(constructor is not null, "Constructor missing.");
        Require((constructor!.Flags == 6278) & (constructor.Signature == "System.Void(System.String,System.Int32)"), "Constructor signature/flags mismatch.");
        Require(constructor!.Parameters.SequenceEqual(["1:name:0:-", "2:id:0:-"], StringComparer.Ordinal), "Constructor parameter names/order/defaults mismatch.");
        Require(!HasNullableAttribute(metadata, DataFormatType), "DataFormat unexpectedly carries nullable metadata.");

        var expected = profile switch
        {
            "ref" => (Fields: 0, Methods: 3, Interfaces: 0, MethodImpls: 0, GetterFlags: 2182, CreateFlags: -1),
            "runtime" => (Fields: 2, Methods: 4, Interfaces: 2, MethodImpls: 1, GetterFlags: 2534, CreateFlags: 145),
            _ => (Fields: 2, Methods: 3, Interfaces: 0, MethodImpls: 0, GetterFlags: 2182, CreateFlags: -1),
        };
        Require(receipt.Fields.Length == expected.Fields, $"{profile} field count {receipt.Fields.Length}; expected {expected.Fields}.");
        Require(receipt.Methods.Length == expected.Methods, $"{profile} method count {receipt.Methods.Length}; expected {expected.Methods}.");
        Require(receipt.Interfaces.Length == expected.Interfaces, $"{profile} interface count {receipt.Interfaces.Length}; expected {expected.Interfaces}.");
        Require(receipt.MethodImpls.Length == expected.MethodImpls, $"{profile} MethodImpl count {receipt.MethodImpls.Length}; expected {expected.MethodImpls}.");
        Require(receipt.Counts.EndsWith("events=0;nested=0", StringComparison.Ordinal), $"{profile} unexpectedly declares events or nested types.");
        Require(receipt.Methods.Where(method => method.Name is "get_Id" or "get_Name").All(method => method.Flags == expected.GetterFlags), $"{profile} getter flags mismatch.");
        var create = receipt.Methods.Where(method => method.Name.EndsWith(".Create", StringComparison.Ordinal)).ToArray();
        Require(create.Length == (expected.CreateFlags < 0 ? 0 : 1), $"{profile} Create count mismatch.");
        Require(expected.CreateFlags < 0 || create[0].Flags == expected.CreateFlags, $"{profile} Create flags mismatch.");

        if (profile == "ref")
        {
            Require(ContainsInOrder(constructor.Body, "System.Object::.ctor", "ret"), "REF constructor body mismatch.");
            Require(receipt.Methods.Where(method => method.Name is "get_Id" or "get_Name").All(method => method.Body.SequenceEqual(["ldnull", "throw"], StringComparer.Ordinal)), "REF accessor body mismatch.");
            return;
        }

        Require(receipt.Fields.Select(field => $"{field.Name}|{field.Flags}|{field.Signature}").SequenceEqual(["<Id>k__BackingField|33|System.Int32", "<Name>k__BackingField|33|System.String"], StringComparer.Ordinal), $"{profile} backing-field profile mismatch.");
        Require(receipt.Fields.All(field => field.Attributes.SequenceEqual(["System.Runtime.CompilerServices.CompilerGeneratedAttribute"], StringComparer.Ordinal)), $"{profile} backing-field attributes mismatch.");
        var resourceGetter = profile == "runtime"
            ? "MS.Internal.PresentationCore.SR::get_DataObject_EmptyFormatNotAllowed"
            : "System.Windows.DataFormatResources::get_DataObject_EmptyFormatNotAllowed";
        Require(ContainsInOrder(constructor.Body, "System.Object::.ctor", "System.ArgumentNullException::ThrowIfNull", "System.String::get_Length", "brtrue", resourceGetter, "System.ArgumentException::.ctor:System.Void(System.String)", "stfld System.Windows.DataFormat::<Name>k__BackingField", "stfld System.Windows.DataFormat::<Id>k__BackingField", "ret"), $"{profile} constructor symbolic IL order mismatch: {string.Join(" | ", constructor.Body)}");
        Require(Array.FindIndex(constructor.Body, value => value.Contains("stfld", StringComparison.Ordinal)) > Array.FindIndex(constructor.Body, value => value.Contains("System.ArgumentException::.ctor", StringComparison.Ordinal)), $"{profile} stores a field before empty-name validation.");
        var body = string.Join('|', constructor.Body);
        Require(body.Contains("ldarg.0|ldarg.1|stfld System.Windows.DataFormat::<Name>k__BackingField", StringComparison.Ordinal), $"{profile} does not store the exact name argument.");
        Require(body.Contains("ldarg.0|ldarg.2|stfld System.Windows.DataFormat::<Id>k__BackingField", StringComparison.Ordinal), $"{profile} does not store the exact id argument.");
        Require(!constructor.Body.Any(value => value.Contains("::Trim", StringComparison.Ordinal) | value.Contains("::Intern", StringComparison.Ordinal) | value.Contains("::Copy", StringComparison.Ordinal) | value.Contains("DataFormatsCore", StringComparison.Ordinal) | value.Contains(".Ole.", StringComparison.Ordinal)), $"{profile} constructor contains forbidden normalization/lookup behavior.");
        ValidateGetter(receipt.Methods.Single(method => method.Name == "get_Name"), "<Name>k__BackingField");
        ValidateGetter(receipt.Methods.Single(method => method.Name == "get_Id"), "<Id>k__BackingField");
        if (profile == "runtime")
        {
            Require(receipt.Interfaces.SequenceEqual(["System.Private.Windows.Ole.IDataFormat", "System.Private.Windows.Ole.IDataFormat`1<System.Windows.DataFormat>"], StringComparer.Ordinal), $"Runtime interface names mismatch: {string.Join(" | ", receipt.Interfaces)}");
            Require(receipt.MethodImpls.Length == 1, "Runtime MethodImpl count mismatch.");
            Require(receipt.MethodImpls[0].Contains(".Create", StringComparison.Ordinal), "Runtime MethodImpl mapping mismatch.");
            Require(ContainsInOrder(create[0].Body, "newobj System.Windows.DataFormat::.ctor", "ret"), "Runtime Create symbolic IL mismatch.");
        }
    }

    private static void ValidateGetter(MemberReceipt getter, string fieldName)
    {
        var effective = getter.Body.Where(value => value != "nop").ToArray();
        Require(effective.Length == 3, $"{getter.Name} symbolic IL length mismatch.");
        Require((effective[0] == "ldarg.0") & effective[1].Contains($"ldfld System.Windows.DataFormat::{fieldName}", StringComparison.Ordinal) & (effective[2] == "ret"), $"{getter.Name} symbolic IL mismatch.");
    }

    private static string[] ReadRequiredBody(PEReader pe, MethodDefinition method, MetadataReader metadata, TypeProvider provider)
    {
        Require(method.RelativeVirtualAddress != 0, "Selected method has no IL body.");
        return DecodeBody(pe.GetMethodBody(method.RelativeVirtualAddress), metadata, provider);
    }

    private static string[] DecodeBody(MethodBodyBlock body, MetadataReader metadata, TypeProvider provider)
    {
        var bytes = body.GetILBytes()!;
        var values = new List<string>();
        var offset = 0;
        while (offset < bytes.Length)
        {
            var first = bytes[offset++];
            Require(first != 0xfe, "Two-byte IL opcodes are outside the sealed DataFormat profile.");
            var code = (short)first;
            var opcode = OpCodes[code];
            Require(AllowedOperands.Contains(opcode.OperandType), $"Unsupported IL operand {opcode.OperandType}.");
            var operand = opcode.OperandType == OperandType.InlineNone
                ? string.Empty
                : opcode.OperandType == OperandType.ShortInlineBrTarget
                    ? $"IL_{offset + unchecked((sbyte)bytes[offset++]):x4}"
                    : ReadToken(bytes, ref offset, provider);
            values.Add(string.IsNullOrEmpty(operand) ? opcode.Name! : $"{opcode.Name} {operand}");
        }

        return [.. values];
    }

    private static string ReadToken(byte[] bytes, ref int offset, TypeProvider provider)
    {
        var token = ReadInt32(bytes, ref offset);
        return provider.Member(MetadataTokens.Handle(token));
    }

    private static int ReadInt32(byte[] bytes, ref int offset)
    {
        var value = BitConverter.ToInt32(bytes, offset);
        offset += 4;
        return value;
    }

    private static ResourceReceipt InspectResources(string mainPath, string satelliteRoot, IReadOnlyDictionary<string, ExpectedResource> expected)
    {
        var resources = new List<ResourceEntryReceipt>();
        foreach (var pair in expected.OrderBy(pair => pair.Key == "neutral" ? string.Empty : pair.Key, StringComparer.Ordinal))
        {
            var path = pair.Key == "neutral"
                ? Path.GetFullPath(mainPath)
                : Path.Combine(Path.GetFullPath(satelliteRoot), pair.Key, "PresentationCore.resources.dll");
            resources.Add(InspectResource(path, pair.Key, pair.Value));
        }

        var receipt = new ResourceReceipt
        {
            Kind = "resources",
            MainFile = Path.GetFullPath(mainPath),
            Resources = [.. resources],
        };
        receipt.Contract = BuildResourceContract(receipt.Resources);
        return receipt;
    }

    private static ResourceEntryReceipt InspectResource(string path, string culture, ExpectedResource expected)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata | pe.PEHeaders.CorHeader is null)
        {
            throw new BadImageFormatException($"No managed metadata/resources: {path}");
        }

        var metadata = pe.GetMetadataReader();
        var assembly = metadata.GetAssemblyDefinition();
        var actualCulture = AssemblyCulture(metadata, assembly);
        Require(actualCulture == culture, $"Resource culture mismatch: {actualCulture} != {culture}.");
        var physicalName = culture == "neutral" ? ResourceName : $"System.Windows.DataFormatResources.{culture}.resources";
        var selected = metadata.ManifestResources
            .Select(handle => metadata.GetManifestResource(handle))
            .Where(resource => metadata.GetString(resource.Name) == physicalName)
            .ToArray();
        Require(selected.Length == 1, $"Expected one {physicalName}; observed {selected.Length}.");
        Require(selected[0].Implementation.IsNil, $"Resource {physicalName} is not embedded.");
        var directory = pe.PEHeaders.CorHeader!.ResourcesDirectory;
        var content = pe.GetSectionData(directory.RelativeVirtualAddress).GetContent();
        var start = checked((int)selected[0].Offset);
        Require((start >= 0) & (start + 4 <= content.Length), $"Invalid resource offset for {culture}.");
        var length = BitConverter.ToInt32(content.AsSpan(start, 4));
        Require((length >= 0) & (start + 4 + length <= content.Length), $"Invalid resource length for {culture}.");
        using var resourceStream = new MemoryStream(content.Slice(start + 4, length).ToArray(), false);
        using var reader = new ResourceReader(resourceStream);
        var values = new List<(string Key, object? Value)>();
        foreach (DictionaryEntry entry in reader)
        {
            values.Add(((string)entry.Key, entry.Value));
        }

        values.Sort((left, right) => StringComparer.Ordinal.Compare(left.Key, right.Key));
        Require(values.Count == 1, $"Resource {culture} key count {values.Count}; expected 1.");
        Require(values[0].Key == expected.Key, $"Resource key mismatch for {culture}.");
        Require(values[0].Value is string, $"Resource value is not text for {culture}.");
        var text = (string)values[0].Value!;
        Require(text == expected.Value, $"Resource value mismatch for {culture}.");
        return new ResourceEntryReceipt
        {
            Culture = culture,
            File = Path.GetFullPath(path),
            Sha256 = HashFile(path),
            Assembly = $"{metadata.GetString(assembly.Name)}|{assembly.Version}|{actualCulture}",
            Resource = physicalName,
            Key = values[0].Key,
            ValueSha256 = HashText(text),
        };
    }

    private static IReadOnlyDictionary<string, ExpectedResource> ReadResourceValues(string path)
    {
        RequireContractFile(path, ResourceContractHash, "resource values");
        var rows = File.ReadAllLines(path);
        var result = new Dictionary<string, ExpectedResource>(StringComparer.Ordinal);
        foreach (var row in rows.Skip(1))
        {
            var columns = row.Split('\t');
            Require(columns.Length == 3, "Malformed resource-values row.");
            Require(result.TryAdd(columns[0], new ExpectedResource(columns[1], columns[2])), "Duplicate resource-values row.");
        }

        Require(result.Keys.OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(Cultures.Append("neutral").OrderBy(value => value, StringComparer.Ordinal), StringComparer.Ordinal), "Resource-values culture set mismatch.");
        return result;
    }

    private static PackageReceipt InspectAndExtractPackage(string packagePath, string candidateVersion, string outputRoot)
    {
        var fullPath = Path.GetFullPath(packagePath);
        using var archive = ZipFile.OpenRead(fullPath);
        var entries = archive.Entries.OrderBy(entry => entry.FullName, StringComparer.Ordinal).ToArray();
        var ordinal = new HashSet<string>(StringComparer.Ordinal);
        var folded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<PackageEntryReceipt>();
        foreach (var entry in entries)
        {
            Require(!entry.FullName.EndsWith('/'), $"Directory archive entry is forbidden: {entry.FullName}");
            ValidateArchivePath(entry.FullName);
            Require(ordinal.Add(entry.FullName), $"Duplicate archive entry: {entry.FullName}");
            Require(folded.Add(entry.FullName), $"Case-colliding archive entry: {entry.FullName}");
            var destination = Path.Combine(outputRoot, "extracted", entry.FullName.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            long length;
            using (var input = entry.Open())
            using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output);
                output.Flush();
                length = output.Length;
            }

            rows.Add(new PackageEntryReceipt { Path = entry.FullName, Size = length, Sha256 = HashFile(destination) });
        }

        ValidatePackageInventory(rows.Select(row => row.Path).ToArray());
        var nuspecName = rows.Single(row => row.Path.EndsWith(".nuspec", StringComparison.Ordinal)).Path;
        ValidateNuspec(Path.Combine(outputRoot, "extracted", nuspecName), candidateVersion);
        return new PackageReceipt
        {
            Kind = "package",
            File = fullPath,
            Sha256 = HashFile(fullPath),
            Version = candidateVersion,
            Entries = [.. rows],
        };
    }

    private static void ValidateArchivePath(string name)
    {
        Require(!string.IsNullOrEmpty(name), "Empty archive entry name.");
        Require(!name.StartsWith('/') & !name.StartsWith('\\') & !Path.IsPathRooted(name), $"Absolute archive entry: {name}");
        Require(!name.Contains('\\'), $"Backslash archive entry: {name}");
        var components = name.Split('/');
        Require(components.All(component => (component.Length > 0) & (component != ".") & (component != "..")), $"Traversal or empty archive component: {name}");
        Require(!components[0].Contains(':'), $"Drive-qualified archive entry: {name}");
    }

    private static void ValidatePackageInventory(string[] paths)
    {
        Require(paths.Count(path => path.EndsWith(".nuspec", StringComparison.Ordinal)) == 1, "Package nuspec count mismatch.");
        Require(paths.Contains("README.md", StringComparer.Ordinal) & paths.Contains("LICENSE", StringComparer.Ordinal) & paths.Contains("rpf-icon.png", StringComparer.Ordinal), "Package readme/license/icon inventory mismatch.");
        Require(paths.Contains("[Content_Types].xml", StringComparer.Ordinal) & paths.Contains("_rels/.rels", StringComparer.Ordinal), "Package OPC inventory mismatch.");
        Require(paths.Count(path => path.StartsWith("package/services/metadata/core-properties/", StringComparison.Ordinal) & path.EndsWith(".psmdcp", StringComparison.Ordinal)) == 1, "Package core-properties inventory mismatch.");
        Require(!paths.Any(path => path.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase) | path.Contains("symbols", StringComparison.OrdinalIgnoreCase) | path.StartsWith("src/", StringComparison.OrdinalIgnoreCase)), "Package symbol/source policy mismatch.");
        foreach (var tfm in Tfms)
        {
            Require(paths.Count(path => path == $"lib/{tfm}/PresentationCore.dll") == 1, $"{tfm} primary assembly count mismatch.");
            Require(paths.Count(path => path == $"lib/{tfm}/PresentationCore.xml") == 1, $"{tfm} XML documentation count mismatch.");
            foreach (var culture in Cultures)
            {
                Require(paths.Count(path => path == $"lib/{tfm}/{culture}/PresentationCore.resources.dll") == 1, $"{tfm}/{culture} satellite count mismatch.");
            }
        }

        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "README.md", "LICENSE", "rpf-icon.png", "[Content_Types].xml", "_rels/.rels",
        };
        Require(paths.All(path => allowed.Contains(path) | path.EndsWith(".nuspec", StringComparison.Ordinal) | path.StartsWith("package/services/metadata/core-properties/", StringComparison.Ordinal) | path.StartsWith("lib/", StringComparison.Ordinal)), "Unexpected package entry.");
        Require(paths.Length == 67, $"Package entry count {paths.Length}; expected 67.");
    }

    private static void ValidateNuspec(string path, string candidateVersion)
    {
        var document = XDocument.Load(path, LoadOptions.None);
        var metadataRows = document.Root!.Elements().Where(element => element.Name.LocalName == "metadata").ToArray();
        Require(metadataRows.Length == 1, "Nuspec metadata element count mismatch.");
        var metadata = metadataRows[0];
        string Required(string name)
        {
            var rows = metadata.Elements().Where(element => element.Name.LocalName == name).ToArray();
            Require(rows.Length == 1, $"Nuspec {name} count mismatch.");
            return rows[0].Value;
        }
        Require(Required("id") == "RPF.PresentationCore", "Nuspec package ID mismatch.");
        Require(Required("version") == candidateVersion, "Nuspec version mismatch.");
        Require(Required("readme") == "README.md", "Nuspec readme mismatch.");
        Require(Required("icon") == "rpf-icon.png", "Nuspec icon mismatch.");
        var license = metadata.Elements().SingleOrDefault(element => element.Name.LocalName == "license");
        Require(license is not null, "Nuspec license missing.");
        var licenseType = license!.Attribute("type");
        Require(licenseType is not null, "Nuspec license type missing.");
        Require((licenseType!.Value == "file") & (license.Value == "LICENSE"), "Nuspec license mismatch.");
        var groups = metadata.Descendants().Where(element => element.Name.LocalName == "group").OrderBy(element => element.Attribute("targetFramework")?.Value, StringComparer.Ordinal).ToArray();
        Require(groups.Select(group => group.Attribute("targetFramework")?.Value).SequenceEqual(Tfms.OrderBy(value => value, StringComparer.Ordinal), StringComparer.Ordinal), "Nuspec dependency TFM groups mismatch.");
        foreach (var group in groups)
        {
            var dependencies = group.Elements().Where(element => element.Name.LocalName == "dependency").OrderBy(element => element.Attribute("id")?.Value, StringComparer.Ordinal).ToArray();
            Require(dependencies.Length == 4, "Nuspec dependency count mismatch.");
            foreach (var dependency in dependencies)
            {
                var id = dependency.Attribute("id")?.Value;
                var expectedVersion = id == "ReactiveUI.Primitives" ? "9.0.0" : candidateVersion;
                Require(id is "RPF.Input.Manipulations" or "RPF.System.Xaml" or "RPF.WindowsBase.Canonical" or "ReactiveUI.Primitives", $"Unexpected nuspec dependency {id}.");
                var dependencyVersion = dependency.Attribute("version");
                var dependencyExclude = dependency.Attribute("exclude");
                Require((dependencyVersion is not null) & (dependencyExclude is not null), $"Nuspec dependency attributes missing for {id}.");
                Require((dependencyVersion!.Value == expectedVersion) & (dependencyExclude!.Value == "Build,Analyzers"), $"Nuspec dependency policy mismatch for {id}.");
            }
        }
    }

    private static T ReadReceipt<T>(string path, string expectedKind) where T : ReceiptBase
    {
        var receipt = JsonSerializer.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8), JsonOptions) ?? throw new JsonException("Receipt is null.");
        Require(receipt.Kind == expectedKind, $"Expected {expectedKind} receipt kind.");
        Require(!string.IsNullOrEmpty(receipt.Contract), $"Expected nonempty {expectedKind} contract.");
        return receipt;
    }

    private static void WriteCreateNew<T>(string path, T value)
    {
        var fullPath = Path.GetFullPath(path);
        if (File.Exists(fullPath) | Directory.Exists(fullPath))
        {
            throw new IOException($"Receipt/output collision: {fullPath}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, value, JsonOptions);
        stream.WriteByte((byte)'\n');
    }

    private static string BuildMetadataContract(MetadataReceipt receipt)
    {
        var clone = new MetadataReceipt
        {
            Kind = receipt.Kind,
            Profile = receipt.Profile,
            Actor = "normalized",
            Assembly = NormalizeCoreLibrary(receipt.Assembly),
            Type = NormalizeCoreLibrary(receipt.Type),
            Counts = receipt.Counts,
            Fields = receipt.Fields,
            Properties = receipt.Properties,
            Methods = receipt.Methods.Select(NormalizeMember).ToArray(),
            Interfaces = receipt.Interfaces.Select(NormalizeCoreLibrary).ToArray(),
            MethodImpls = receipt.MethodImpls.Select(NormalizeCoreLibrary).ToArray(),
            Helper = receipt.Helper,
            Resources = null,
            Contract = string.Empty,
        };
        return JsonSerializer.Serialize(clone, JsonOptions);
    }

    private static MemberReceipt NormalizeMember(MemberReceipt member) => new()
    {
        Name = member.Name,
        Flags = member.Flags,
        ImplFlags = member.ImplFlags,
        Signature = NormalizeCoreLibrary(member.Signature),
        GetterFlags = member.GetterFlags,
        Setter = member.Setter,
        Parameters = member.Parameters,
        Attributes = member.Attributes,
        Body = member.Body.Select(value => NormalizeOffsets(NormalizeCoreLibrary(value))).ToArray(),
    };

    private static string NormalizeCoreLibrary(string value) => value.Replace("System.Private.CoreLib", "CORELIB", StringComparison.Ordinal).Replace("System.Runtime", "CORELIB", StringComparison.Ordinal).Replace("mscorlib", "CORELIB", StringComparison.Ordinal);

    private static string NormalizeOffsets(string value)
    {
        var index = value.IndexOf("IL_", StringComparison.Ordinal);
        return index < 0 ? value : value[..index] + "IL_TARGET";
    }

    private static string BuildResourceContract(IEnumerable<ResourceEntryReceipt> resources) => string.Join('\n', resources.Select(value => $"{value.Culture}\t{value.Assembly}\t{value.Resource}\t{value.Key}\t{value.ValueSha256}"));

    private static string AssemblyCulture(MetadataReader metadata, AssemblyDefinition assembly) => assembly.Culture.IsNil ? "neutral" : metadata.GetString(assembly.Culture);

    private static string[] ReadAttributes(MetadataReader metadata, CustomAttributeHandleCollection handles) => handles.Select(handle =>
    {
        var attribute = metadata.GetCustomAttribute(handle);
        return AttributeTypeName(metadata, attribute.Constructor);
    }).OrderBy(value => value, StringComparer.Ordinal).ToArray();

    private static string AttributeTypeName(MetadataReader metadata, EntityHandle constructor)
    {
        Require(constructor.Kind == HandleKind.MemberReference, "Local custom-attribute constructor is outside the sealed profile.");
        return new TypeProvider(metadata).Type(metadata.GetMemberReference((MemberReferenceHandle)constructor).Parent);
    }

    private static bool HasNullableAttribute(MetadataReader metadata, string typeName)
    {
        var type = metadata.TypeDefinitions.Select(handle => metadata.GetTypeDefinition(handle)).Single(value => FullName(metadata, value) == typeName);
        var attributes = ReadAttributes(metadata, type.GetCustomAttributes())
            .Concat(type.GetMethods().SelectMany(handle => ReadAttributes(metadata, metadata.GetMethodDefinition(handle).GetCustomAttributes())))
            .Concat(type.GetProperties().SelectMany(handle => ReadAttributes(metadata, metadata.GetPropertyDefinition(handle).GetCustomAttributes())));
        return attributes.Any(name => name.Contains("Nullable", StringComparison.Ordinal));
    }

    private static bool ContainsInOrder(IEnumerable<string> values, params string[] fragments)
    {
        var index = 0;
        foreach (var value in values)
        {
            if (!value.Contains(fragments[index], StringComparison.Ordinal))
            {
                continue;
            }

            ++index;
            if (index == fragments.Length)
            {
                return true;
            }
        }

        return false;
    }

    private static void RequireContractFile(string path, string expectedHash, string label) => Require(HashFile(path) == expectedHash, $"Pinned {label} contract hash mismatch.");

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new ContractException(message);
        }
    }

    private static string HashFile(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static string HashText(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static string FullName(MetadataReader metadata, TypeDefinition type) => string.IsNullOrEmpty(metadata.GetString(type.Namespace)) ? metadata.GetString(type.Name) : $"{metadata.GetString(type.Namespace)}.{metadata.GetString(type.Name)}";
    private static string Signature(MethodSignature<string> signature) => $"{signature.ReturnType}({string.Join(',', signature.ParameterTypes)})";

    private sealed class UsageException : Exception;
    private sealed class ContractException(string message) : Exception(message);
    private sealed record ExpectedResource(string Key, string Value);

    /// <summary>Base deterministic receipt.</summary>
    private abstract class ReceiptBase
    {
        /// <summary>Receipt kind.</summary>
        public string Kind { get; set; } = string.Empty;
        /// <summary>Normalized contract.</summary>
        public string Contract { get; set; } = string.Empty;
    }

    /// <summary>Metadata receipt.</summary>
    private sealed class MetadataReceipt : ReceiptBase
    {
        public string Profile { get; set; } = string.Empty;
        public string Actor { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
        public string Assembly { get; set; } = string.Empty;
        public string Mvid { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Counts { get; set; } = string.Empty;
        public MemberReceipt[] Fields { get; set; } = [];
        public MemberReceipt[] Properties { get; set; } = [];
        public MemberReceipt[] Methods { get; set; } = [];
        public string[] Interfaces { get; set; } = [];
        public string[] MethodImpls { get; set; } = [];
        public HelperReceipt? Helper { get; set; }
        public ResourceEntryReceipt[]? Resources { get; set; }
    }

    /// <summary>Member metadata and symbolic IL.</summary>
    private sealed class MemberReceipt
    {
        public string Name { get; set; } = string.Empty;
        public int Flags { get; set; }
        public int ImplFlags { get; set; }
        public string Signature { get; set; } = string.Empty;
        public int? GetterFlags { get; set; }
        public bool Setter { get; set; }
        public string[] Parameters { get; set; } = [];
        public string[] Attributes { get; set; } = [];
        public string[] Body { get; set; } = [];
    }

    /// <summary>Resource helper metadata.</summary>
    private sealed class HelperReceipt
    {
        public int TypeFlags { get; set; }
        public MemberReceipt[] Fields { get; set; } = [];
        public MemberReceipt[] Properties { get; set; } = [];
        public MemberReceipt[] Methods { get; set; } = [];
    }

    /// <summary>Compiled resource receipt.</summary>
    private sealed class ResourceReceipt : ReceiptBase
    {
        public string MainFile { get; set; } = string.Empty;
        public ResourceEntryReceipt[] Resources { get; set; } = [];
    }

    /// <summary>One compiled resource assembly.</summary>
    private sealed class ResourceEntryReceipt
    {
        public string Culture { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
        public string Assembly { get; set; } = string.Empty;
        public string Resource { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string ValueSha256 { get; set; } = string.Empty;
    }

    /// <summary>Package inspection receipt.</summary>
    private sealed class PackageReceipt : ReceiptBase
    {
        public string File { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public PackageEntryReceipt[] Entries { get; set; } = [];
    }

    /// <summary>One package entry.</summary>
    private sealed class PackageEntryReceipt
    {
        public string Path { get; set; } = string.Empty;
        public long Size { get; set; }
        public string Sha256 { get; set; } = string.Empty;
    }

    /// <summary>Normalized comparison receipt.</summary>
    private sealed class ComparisonReceipt : ReceiptBase
    {
        public string LeftSha256 { get; set; } = string.Empty;
        public string RightSha256 { get; set; } = string.Empty;
        public string ContractSha256 { get; set; } = string.Empty;
    }

    private sealed class TypeProvider(MetadataReader metadata) : ISignatureTypeProvider<string, object?>
    {
        public string Type(EntityHandle handle) => handle.IsNil ? "-" : handle.Kind switch
        {
            HandleKind.TypeDefinition => GetTypeFromDefinition(metadata, (TypeDefinitionHandle)handle, 0),
            HandleKind.TypeReference => GetTypeFromReference(metadata, (TypeReferenceHandle)handle, 0),
            HandleKind.TypeSpecification => GetTypeFromSpecification(metadata, null, (TypeSpecificationHandle)handle, 0),
            _ => $"{handle.Kind}:0x{MetadataTokens.GetToken(handle):x8}",
        };

        public string Member(Handle handle) => handle.Kind switch
        {
            HandleKind.MethodDefinition => Method((MethodDefinitionHandle)handle),
            HandleKind.FieldDefinition => Field((FieldDefinitionHandle)handle),
            HandleKind.MemberReference => MemberReference((MemberReferenceHandle)handle),
            HandleKind.TypeDefinition or HandleKind.TypeReference or HandleKind.TypeSpecification => Type((EntityHandle)handle),
            HandleKind.UserString => $"string:{metadata.GetUserString((UserStringHandle)handle)}",
            HandleKind.StandaloneSignature => $"signature:0x{MetadataTokens.GetToken(handle):x8}",
            _ => $"{handle.Kind}:0x{MetadataTokens.GetToken(handle):x8}",
        };

        private string Method(MethodDefinitionHandle handle)
        {
            var method = metadata.GetMethodDefinition(handle);
            return $"{FullName(metadata, metadata.GetTypeDefinition(method.GetDeclaringType()))}::{metadata.GetString(method.Name)}:{Signature(method.DecodeSignature(this, null))}";
        }

        private string Field(FieldDefinitionHandle handle)
        {
            var field = metadata.GetFieldDefinition(handle);
            return $"{FullName(metadata, metadata.GetTypeDefinition(field.GetDeclaringType()))}::{metadata.GetString(field.Name)}:{field.DecodeSignature(this, null)}";
        }

        private string MemberReference(MemberReferenceHandle handle)
        {
            var member = metadata.GetMemberReference(handle);
            var signature = member.GetKind() == MemberReferenceKind.Method ? Signature(member.DecodeMethodSignature(this, null)) : member.DecodeFieldSignature(this, null);
            return $"{Type(member.Parent)}::{metadata.GetString(member.Name)}:{signature}";
        }

        public string GetArrayType(string elementType, ArrayShape shape) => $"{elementType}[{new string(',', shape.Rank - 1)}]";
        public string GetByReferenceType(string elementType) => $"{elementType}&";
        public string GetFunctionPointerType(MethodSignature<string> signature) => $"methodptr{Signature(signature)}";
        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => $"{genericType}<{string.Join(',', typeArguments)}>";
        public string GetGenericMethodParameter(object? genericContext, int index) => $"!!{index}";
        public string GetGenericTypeParameter(object? genericContext, int index) => $"!{index}";
        public string GetModifiedType(string modifierType, string unmodifiedType, bool isRequired) => $"{unmodifiedType} {(isRequired ? "modreq" : "modopt")}({modifierType})";
        public string GetPinnedType(string elementType) => $"{elementType} pinned";
        public string GetPointerType(string elementType) => $"{elementType}*";
        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => $"System.{typeCode}";
        public string GetSZArrayType(string elementType) => $"{elementType}[]";
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => FullName(reader, reader.GetTypeDefinition(handle));
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
        {
            var type = reader.GetTypeReference(handle);
            var name = reader.GetString(type.Name);
            var ns = reader.GetString(type.Namespace);
            return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
        }
        public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);

        public void SelfCheck(MethodDefinitionHandle methodHandle)
        {
            var signature = metadata.GetMethodDefinition(methodHandle).DecodeSignature(this, null);
            var values = new List<string>
            {
                Type(default),
                Type(MetadataTokens.EntityHandle(0x20000001)),
                Member(methodHandle),
                Member(metadata.GetMethodDefinition(methodHandle).GetDeclaringType()),
                Member(MetadataTokens.FieldDefinitionHandle(1)),
                Member(MetadataTokens.MemberReferenceHandle(1)),
                Member(MetadataTokens.UserStringHandle(1)),
                Member(MetadataTokens.EntityHandle(0x20000001)),
                GetArrayType("T", new ArrayShape(2, ImmutableArray<int>.Empty, ImmutableArray<int>.Empty)),
                GetByReferenceType("T"),
                GetFunctionPointerType(signature),
                GetGenericInstantiation("G", ["T"]),
                GetGenericMethodParameter(null, 0),
                GetGenericTypeParameter(null, 0),
                GetModifiedType("M", "T", true),
                GetModifiedType("M", "T", false),
                GetPinnedType("T"),
                GetPointerType("T"),
                GetSZArrayType("T"),
            };
            foreach (var handle in metadata.TypeReferences)
            {
                values.Add(Type(handle));
            }
            values.Add(Type(MetadataTokens.TypeSpecificationHandle(1)));
            values.Add(Member(MetadataTokens.TypeSpecificationHandle(1)));
            foreach (var handle in metadata.MemberReferences)
            {
                values.Add(Member(handle));
            }
            values.AddRange(Enum.GetValues<PrimitiveTypeCode>().Select(GetPrimitiveType));
            Require(values.All(value => !string.IsNullOrEmpty(value)), "Signature codec self-check failed.");
            Require(!ContainsInOrder(["codec"], "absent"), "Signature codec order negative failed.");
        }
    }
}

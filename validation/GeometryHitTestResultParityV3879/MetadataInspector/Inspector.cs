// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GeometryHitTestResultParity.MetadataInspector;

/// <summary>Reads exact metadata and symbolic IL without loading inspected assemblies.</summary>
internal static partial class Inspector
{
    /// <summary>The candidate profile name.</summary>
    private const string CandidateProfile = "candidate";

    /// <summary>The command receipt key.</summary>
    private const string CommandKey = "command";

    /// <summary>The success receipt key.</summary>
    private const string SuccessKey = "success";

    /// <summary>The contract JSON key.</summary>
    private const string ContractKey = "contract";

    /// <summary>The carrier JSON key.</summary>
    private const string CarrierKey = "carrier";

    /// <summary>The flags JSON key.</summary>
    private const string FlagsKey = "flags";

    /// <summary>The constructor JSON key.</summary>
    private const string ConstructorKey = "constructor";

    /// <summary>The metadata constructor name.</summary>
    private const string ConstructorName = ".ctor";

    /// <summary>The detail-getter metadata name.</summary>
    private const string DetailGetterName = "get_IntersectionDetail";

    /// <summary>The visual-getter JSON key.</summary>
    private const string VisualGetterKey = "visualGetter";

    /// <summary>The visual-getter metadata name.</summary>
    private const string GetVisualHitName = "get_VisualHit";

    /// <summary>The visual-property JSON key.</summary>
    private const string VisualPropertyKey = "visualProperty";

    /// <summary>The visual-property metadata name.</summary>
    private const string VisualHitName = "VisualHit";

    /// <summary>The base visual-constructor JSON key.</summary>
    private const string VisualConstructorKey = "visualConstructor";

    /// <summary>The generic-parameter-count JSON key.</summary>
    private const string GenericParameterCountKey = "genericParameterCount";

    /// <summary>The attribute-count JSON key.</summary>
    private const string AttributeCountKey = "attributeCount";

    /// <summary>The void type name.</summary>
    private const string SystemVoid = "System.Void";

    /// <summary>The canonical visual parameter name.</summary>
    private const string VisualHitParameter = "visualHit";

    /// <summary>The normalized first argument load.</summary>
    private const string LoadArgumentZero = "ldarg:0";

    /// <summary>The normalized second argument load.</summary>
    private const string LoadArgumentOne = "ldarg:1";

    /// <summary>The normalized object-constructor call.</summary>
    private const string ObjectConstructorCall = "call:method:System.Object::.ctor()->System.Void";

    /// <summary>The carrier type flags.</summary>
    private const int CarrierTypeFlags = 1_048_577;

    /// <summary>The base type flags.</summary>
    private const int BaseTypeFlags = 1_048_705;

    /// <summary>The public carrier constructor flags.</summary>
    private const int PublicConstructorFlags = 6_278;

    /// <summary>The internal constructor flags.</summary>
    private const int InternalConstructorFlags = 6_275;

    /// <summary>The public getter flags.</summary>
    private const int PublicGetterFlags = 2_182;

    /// <summary>The carrier method count.</summary>
    private const int CarrierMethodCount = 3;

    /// <summary>The carrier property and selector-row count.</summary>
    private const int PairCount = 2;

    /// <summary>The JSON profile key.</summary>
    private const string ProfileKey = "profile";

    /// <summary>The CLI accessibility mask.</summary>
    private const int AccessibilityMask = 7;

    /// <summary>The family accessibility value.</summary>
    private const int FamilyAccessibility = 4;

    /// <summary>The family-or-assembly accessibility value.</summary>
    private const int FamilyOrAssemblyAccessibility = 5;

    /// <summary>The public accessibility value.</summary>
    private const int PublicAccessibility = 6;

    /// <summary>The canonical carrier type name.</summary>
    private const string CarrierName = "System.Windows.Media.GeometryHitTestResult";

    /// <summary>The canonical base type name.</summary>
    private const string BaseName = "System.Windows.Media.HitTestResult";

    /// <summary>The canonical dependency-object type name.</summary>
    private const string DependencyObjectName = "System.Windows.DependencyObject";

    /// <summary>The canonical visual type name.</summary>
    private const string VisualName = "System.Windows.Media.Visual";

    /// <summary>The canonical detail type name.</summary>
    private const string DetailName = "System.Windows.Media.IntersectionDetail";

    /// <summary>The canonical strong-name public key.</summary>
    private const string FullPublicKey =
        "0024000004800000940000000602000000240000525341310004000001000100" +
        "b5fc90e7027f67871e773a8fde8938c81dd402ba65b9201d60593e96c492651" +
        "e889cc13f1415ebb53fac1131ae0bd333c5ee6021672d9718ea31a8aebd0da00" +
        "72f25d87dba6fc90ffd598ed4da35e44c398c454307e8e33b8426143daec9f5" +
        "96836f97c8f74750e5975c64e2189f45def46b2a2b1247adc3652bf5c308055" +
        "da9";

    /// <summary>The invalid-input exit code.</summary>
    private const int InvalidInputExitCode = 2;

    /// <summary>Receipt formatting settings.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>The complete runtime opcode map.</summary>
    private static readonly Dictionary<ushort, OpCode> OpCodesByValue = CreateOpCodeMap();

    /// <summary>Runs one metadata-inspection command.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>The command exit code.</returns>
    internal static int Run(string[] args)
    {
        try
        {
            return Dispatch(args);
        }
        catch (Exception exception)
        {
            Report(exception);
            return InvalidInputExitCode;
        }
    }

    /// <summary>Dispatches an exact command shape.</summary>
    /// <param name="args">The command arguments.</param>
    /// <returns>The command exit code.</returns>
    private static int Dispatch(string[] args)
    {
        return args switch
        {
            ["verify", var profile, var actor, var receipt] => VerifyCommand(profile, actor, receipt),
            ["compare-base", var before, var after, var receipt] => CompareBaseCommand(before, after, receipt),
            ["self-test", var reference, var runtime, var candidate, var receipt]
                => SelfTestCommand(reference, runtime, candidate, receipt),
            _ => throw new ArgumentException(
                "Usage: verify <ref|runtime|candidate> <assembly.dll> <new-receipt.json> | " +
                "compare-base <before.dll> <after.dll> <new-receipt.json> | " +
                "self-test <ref.dll> <runtime.dll> <candidate.dll> <new-receipt.json>"),
        };
    }

    /// <summary>Reads and verifies one actor.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <param name="actorPath">The actor path.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int VerifyCommand(string profile, string actorPath, string receiptPath)
    {
        var actor = ReadActor(profile, actorPath);
        var passed = Verify(actor[ContractKey]!.AsObject(), out var gates);
        var receipt = new JsonObject
        {
            [CommandKey] = "verify",
            [nameof(profile)] = profile,
            [SuccessKey] = passed,
            [nameof(actor)] = actor,
            [nameof(gates)] = gates,
            ["expectedRawMetadata"] =
                "validation/GeometryHitTestResultParityV3879/metadata/expected-raw-metadata.tsv",
            ["expectedSymbolicIl"] =
                "validation/GeometryHitTestResultParityV3879/metadata/expected-symbolic-il.md",
            ["scope"] = "System.Reflection.Metadata and PEReader only; the actor was never execution-loaded.",
        };
        WriteNew(receiptPath, receipt);
        return passed ? 0 : 1;
    }

    /// <summary>Compares the preserved base contract before and after the slice.</summary>
    /// <param name="beforePath">The pre-slice actor path.</param>
    /// <param name="afterPath">The post-slice actor path.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int CompareBaseCommand(string beforePath, string afterPath, string receiptPath)
    {
        var before = ReadBase(beforePath);
        var after = ReadBase(afterPath);
        var preserved = JsonNode.DeepEquals(before["preserved"], after["preserved"]);
        var beforeSeamAbsent = before["seam"] is null;
        var afterSeamExact = JsonNode.DeepEquals(after["seam"], ExpectedBaseSeam());
        var success = preserved && beforeSeamAbsent && afterSeamExact;
        var receipt = new JsonObject
        {
            [CommandKey] = "compare-base",
            [nameof(success)] = success,
            [nameof(before)] = before,
            [nameof(after)] = after,
            [nameof(preserved)] = preserved,
            [nameof(beforeSeamAbsent)] = beforeSeamAbsent,
            [nameof(afterSeamExact)] = afterSeamExact,
        };
        WriteNew(receiptPath, receipt);
        return success ? 0 : 1;
    }

    /// <summary>Runs positives, verifier mutations, and decoder negatives.</summary>
    /// <param name="referencePath">The official reference actor.</param>
    /// <param name="runtimePath">The official runtime actor.</param>
    /// <param name="candidatePath">The candidate runtime actor.</param>
    /// <param name="receiptPath">The new receipt path.</param>
    /// <returns>The gate exit code.</returns>
    private static int SelfTestCommand(
        string referencePath,
        string runtimePath,
        string candidatePath,
        string receiptPath)
    {
        var reference = ReadActor("ref", referencePath);
        var runtime = ReadActor("runtime", runtimePath);
        var candidate = ReadActor(CandidateProfile, candidatePath);
        var tests = new JsonArray();
        AddTest(tests, "positive.ref", Verify(reference[ContractKey]!.AsObject(), out _));
        AddTest(tests, "positive.runtime", Verify(runtime[ContractKey]!.AsObject(), out _));
        AddTest(tests, "positive.candidate", Verify(candidate[ContractKey]!.AsObject(), out _));
        var contract = candidate[ContractKey]!.AsObject();
        AddTest(tests, "negative.every-contract-leaf", EveryLeafMutationDetected(contract));
        AddIlMutationTests(tests, contract);
        AddDecoderTests(tests);
        AddTypeProviderTests(tests);
        AddSupportTests(tests, candidatePath);
        var success = AllTestsPass(tests);
        var receipt = new JsonObject
        {
            [CommandKey] = "self-test",
            [nameof(success)] = success,
            ["actors"] = new JsonArray(reference, runtime, candidate),
            [nameof(tests)] = tests,
            ["leafVerifier"] = "Every mutated contract leaf is passed to Verify and must be rejected.",
            ["ilVerifier"] = "Exact normalized instruction arrays reject added operations and control flow.",
        };
        WriteNew(receiptPath, receipt);
        return success ? 0 : 1;
    }

    /// <summary>Reads an actor contract from metadata and method bodies.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <param name="actorPath">The assembly path.</param>
    /// <returns>The actor identity and verified contract.</returns>
    private static JsonObject ReadActor(string profile, string actorPath)
    {
        ValidateProfile(profile);
        var fullPath = Path.GetFullPath(actorPath);
        using var stream = File.OpenRead(fullPath);
        using var pe = new PEReader(stream, PEStreamOptions.LeaveOpen);
        var reader = pe.GetMetadataReader();
        var provider = new TypeProvider(reader);
        var contract = ReadContract(profile, reader, pe, provider);
        return new JsonObject
        {
            [nameof(profile)] = profile,
            ["path"] = fullPath,
            ["sha256"] = Hash(fullPath),
            ["length"] = new FileInfo(fullPath).Length,
            [nameof(contract)] = contract,
        };
    }

    /// <summary>Reads the complete selected contract.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <returns>The selected contract.</returns>
    private static JsonObject ReadContract(
        string profile,
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider)
    {
        var assembly = reader.GetAssemblyDefinition();
        var module = reader.GetModuleDefinition();
        var publicKey = reader.GetBlobBytes(assembly.PublicKey);
        var carrierHandle = FindType(reader, CarrierName);
        var baseHandle = FindType(reader, BaseName);
        return new JsonObject
        {
            [nameof(profile)] = profile,
            [nameof(assembly)] = ReadAssembly(reader, assembly, publicKey),
            ["moduleName"] = reader.GetString(module.Name),
            ["dependencyObjectScope"] = FindTypeReferenceScope(reader, DependencyObjectName),
            ["selectedForwarderCount"] = CountSelectedForwarders(reader),
            [CarrierKey] = ReadCarrier(profile, reader, pe, provider, carrierHandle),
            ["base"] = ReadSelectedBase(profile, reader, pe, provider, baseHandle),
        };
    }

    /// <summary>Reads exact assembly identity.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="assembly">The assembly definition.</param>
    /// <param name="publicKey">The complete public key.</param>
    /// <returns>The assembly identity.</returns>
    private static JsonObject ReadAssembly(
        MetadataReader reader,
        AssemblyDefinition assembly,
        byte[] publicKey)
    {
        return new JsonObject
        {
            ["name"] = reader.GetString(assembly.Name),
            ["version"] = assembly.Version.ToString(),
            ["culture"] = reader.GetString(assembly.Culture),
            [FlagsKey] = (int)assembly.Flags,
            [nameof(publicKey)] = Convert.ToHexStringLower(publicKey),
            ["publicKeyToken"] = PublicKeyToken(publicKey),
        };
    }

    /// <summary>Reads the exact carrier envelope and selected members.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="handle">The carrier handle.</param>
    /// <returns>The carrier contract.</returns>
    private static JsonObject ReadCarrier(
        string profile,
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var result = ReadTypeEnvelope(provider, definition);
        result["methodCount"] = definition.GetMethods().Count;
        result["propertyCount"] = definition.GetProperties().Count;
        result["fieldCount"] = definition.GetFields().Count;
        result[ConstructorKey] = ReadRequiredMethod(
            reader,
            pe,
            provider,
            definition,
            ConstructorName,
            [VisualName, DetailName]);
        result["detailGetter"] = ReadRequiredMethod(
            reader,
            pe,
            provider,
            definition,
            DetailGetterName,
            []);
        result[VisualGetterKey] = ReadRequiredMethod(
            reader,
            pe,
            provider,
            definition,
            GetVisualHitName,
            []);
        result["detailProperty"] = ReadRequiredProperty(
            reader,
            provider,
            definition,
            "IntersectionDetail");
        result[VisualPropertyKey] = ReadRequiredProperty(reader, provider, definition, VisualHitName);
        result["detailField"] = profile == "ref"
            ? null
            : ReadRequiredField(reader, provider, definition, "_intersectionDetail");
        return result;
    }

    /// <summary>Reads the selected base envelope, public surface, and required bodies.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="handle">The base handle.</param>
    /// <returns>The base contract.</returns>
    private static JsonObject ReadSelectedBase(
        string profile,
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var result = ReadTypeEnvelope(provider, definition);
        result["publicProtectedFieldCount"] = CountVisibleFields(reader, definition);
        result["publicProtectedMethodCount"] = CountVisibleMethods(reader, definition);
        result["publicProtectedPropertyCount"] = CountVisibleProperties(reader, definition);
        result[VisualGetterKey] = ReadRequiredMethod(reader, pe, provider, definition, GetVisualHitName, []);
        result[VisualPropertyKey] = ReadRequiredProperty(reader, provider, definition, VisualHitName);
        result[VisualConstructorKey] = profile == "ref"
            ? null
            : ReadRequiredMethod(reader, pe, provider, definition, ConstructorName, [DependencyObjectName]);
        result["parameterlessConstructor"] = profile == CandidateProfile
            ? ReadRequiredMethod(reader, pe, provider, definition, ConstructorName, [])
            : null;
        return result;
    }

    /// <summary>Reads type flags and all zero-count envelope guards.</summary>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The type definition.</param>
    /// <returns>The type envelope.</returns>
    private static JsonObject ReadTypeEnvelope(
        TypeProvider provider,
        TypeDefinition definition)
    {
        var nestedTypeCount = 0;
        foreach (var handle in definition.GetNestedTypes())
        {
            _ = handle;
            nestedTypeCount++;
        }

        return new JsonObject
        {
            [FlagsKey] = (int)definition.Attributes,
            ["baseType"] = provider.GetTypeName(definition.BaseType),
            ["interfaceCount"] = definition.GetInterfaceImplementations().Count,
            [GenericParameterCountKey] = definition.GetGenericParameters().Count,
            [AttributeCountKey] = definition.GetCustomAttributes().Count,
            ["eventCount"] = definition.GetEvents().Count,
            [nameof(nestedTypeCount)] = nestedTypeCount,
            ["methodImplementationCount"] = Count(definition.GetMethodImplementations()),
        };
    }

    /// <summary>Reads one exact method and its normalized body.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="parameterTypes">The exact parameter types.</param>
    /// <returns>The method contract.</returns>
    private static JsonObject ReadRequiredMethod(
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        TypeDefinition definition,
        string name,
        string[] parameterTypes)
    {
        MethodDefinitionHandle match = default;
        var matches = 0;
        foreach (var handle in definition.GetMethods())
        {
            var method = reader.GetMethodDefinition(handle);
            if (reader.GetString(method.Name) == name &&
                ParameterTypesEqual(method.DecodeSignature(provider, null).ParameterTypes, parameterTypes))
            {
                match = handle;
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidDataException($"Expected one {name} method; found {matches}.");
        }

        return ReadMethod(reader, pe, provider, match);
    }

    /// <summary>Reads a method row, parameters, attributes, and exact normalized IL.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="handle">The method handle.</param>
    /// <returns>The method contract.</returns>
    private static JsonObject ReadMethod(
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        MethodDefinitionHandle handle)
    {
        var method = reader.GetMethodDefinition(handle);
        var signature = method.DecodeSignature(provider, null);
        var parameters = ReadParameters(reader, method, signature);
        var body = Decode(
            reader,
            pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!,
            provider);
        return new JsonObject
        {
            ["name"] = reader.GetString(method.Name),
            [FlagsKey] = (int)method.Attributes,
            ["implementationFlags"] = (int)method.ImplAttributes,
            ["returnType"] = signature.ReturnType,
            [GenericParameterCountKey] = method.GetGenericParameters().Count,
            [AttributeCountKey] = method.GetCustomAttributes().Count,
            ["returnAttributeCount"] = ReturnAttributeCount(reader, method),
            [nameof(parameters)] = parameters,
            [nameof(body)] = body,
        };
    }

    /// <summary>Reads ordered method parameters.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="method">The method definition.</param>
    /// <param name="signature">The decoded method signature.</param>
    /// <returns>The ordered parameter contract.</returns>
    private static JsonArray ReadParameters(
        MetadataReader reader,
        MethodDefinition method,
        MethodSignature<string> signature)
    {
        var result = new JsonArray();
        foreach (var handle in method.GetParameters())
        {
            var parameter = reader.GetParameter(handle);
            if (parameter.SequenceNumber == 0)
            {
                continue;
            }

            var index = parameter.SequenceNumber - 1;
            result.Add(new JsonObject
            {
                ["name"] = reader.GetString(parameter.Name),
                ["sequence"] = parameter.SequenceNumber,
                [FlagsKey] = (int)parameter.Attributes,
                ["type"] = signature.ParameterTypes[index],
                [AttributeCountKey] = parameter.GetCustomAttributes().Count,
                ["hasDefault"] = !parameter.GetDefaultValue().IsNil,
            });
        }

        return result;
    }

    /// <summary>Counts return-row custom attributes.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="method">The method definition.</param>
    /// <returns>The return attribute count.</returns>
    private static int ReturnAttributeCount(MetadataReader reader, MethodDefinition method)
    {
        foreach (var handle in method.GetParameters())
        {
            var parameter = reader.GetParameter(handle);
            if (parameter.SequenceNumber == 0)
            {
                return parameter.GetCustomAttributes().Count;
            }
        }

        return 0;
    }

    /// <summary>Reads one exact property.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property contract.</returns>
    private static JsonObject ReadRequiredProperty(
        MetadataReader reader,
        TypeProvider provider,
        TypeDefinition definition,
        string name)
    {
        PropertyDefinitionHandle match = default;
        var matches = 0;
        foreach (var handle in definition.GetProperties())
        {
            if (reader.GetString(reader.GetPropertyDefinition(handle).Name) == name)
            {
                match = handle;
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidDataException($"Expected one {name} property; found {matches}.");
        }

        var property = reader.GetPropertyDefinition(match);
        var signature = property.DecodeSignature(provider, null);
        var accessors = property.GetAccessors();
        return new JsonObject
        {
            [nameof(name)] = name,
            [FlagsKey] = (int)property.Attributes,
            ["type"] = signature.ReturnType,
            ["parameterCount"] = signature.ParameterTypes.Length,
            ["getter"] = MethodName(reader, accessors.Getter),
            ["setter"] = MethodName(reader, accessors.Setter),
            ["otherAccessorCount"] = accessors.Others.Length,
            [AttributeCountKey] = property.GetCustomAttributes().Count,
        };
    }

    /// <summary>Reads one exact field.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The field contract.</returns>
    private static JsonObject ReadRequiredField(
        MetadataReader reader,
        TypeProvider provider,
        TypeDefinition definition,
        string name)
    {
        FieldDefinitionHandle match = default;
        var matches = 0;
        foreach (var handle in definition.GetFields())
        {
            if (reader.GetString(reader.GetFieldDefinition(handle).Name) == name)
            {
                match = handle;
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidDataException($"Expected one {name} field; found {matches}.");
        }

        var field = reader.GetFieldDefinition(match);
        return new JsonObject
        {
            [nameof(name)] = name,
            [FlagsKey] = (int)field.Attributes,
            ["type"] = field.DecodeSignature(provider, null),
            [AttributeCountKey] = field.GetCustomAttributes().Count,
        };
    }

    /// <summary>Builds the exact expected selected contract.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <returns>The expected contract.</returns>
    private static JsonObject ExpectedContract(string profile)
    {
        return new JsonObject
        {
            [nameof(profile)] = profile,
            ["assembly"] = ExpectedAssembly(),
            ["moduleName"] = "PresentationCore.dll",
            ["dependencyObjectScope"] = "assembly:WindowsBase",
            ["selectedForwarderCount"] = 0,
            [CarrierKey] = ExpectedCarrier(profile),
            ["base"] = ExpectedBase(profile),
        };
    }

    /// <summary>Builds expected assembly identity.</summary>
    /// <returns>The expected identity.</returns>
    private static JsonObject ExpectedAssembly()
    {
        return new JsonObject
        {
            ["name"] = "PresentationCore",
            ["version"] = "10.0.0.0",
            ["culture"] = string.Empty,
            [FlagsKey] = 1,
            ["publicKey"] = FullPublicKey,
            ["publicKeyToken"] = "31bf3856ad364e35",
        };
    }

    /// <summary>Builds the expected carrier contract.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <returns>The expected carrier.</returns>
    private static JsonObject ExpectedCarrier(string profile)
    {
        var result = ExpectedTypeEnvelope(CarrierTypeFlags, BaseName);
        result["methodCount"] = CarrierMethodCount;
        result["propertyCount"] = PairCount;
        result["fieldCount"] = profile == "ref" ? 0 : 1;
        result[ConstructorKey] = ExpectedMethod(
            ConstructorName,
            PublicConstructorFlags,
            SystemVoid,
            [ExpectedParameter(VisualHitParameter, VisualName, 1), ExpectedParameter("intersectionDetail", DetailName, PairCount)],
            profile == "ref" ? ReferenceCarrierConstructorBody() : CarrierConstructorBody());
        result["detailGetter"] = ExpectedMethod(
            DetailGetterName,
            PublicGetterFlags,
            DetailName,
            [],
            profile == "ref" ? ReferenceThrowBody() : DetailGetterBody());
        result[VisualGetterKey] = ExpectedMethod(
            GetVisualHitName,
            PublicGetterFlags,
            VisualName,
            [],
            profile == "ref" ? ReferenceThrowBody() : CarrierVisualGetterBody());
        result["detailProperty"] = ExpectedProperty("IntersectionDetail", DetailName, DetailGetterName);
        result[VisualPropertyKey] = ExpectedProperty(VisualHitName, VisualName, GetVisualHitName);
        result["detailField"] = profile == "ref" ? null : ExpectedField("_intersectionDetail", DetailName);
        return result;
    }

    /// <summary>Builds the expected selected base contract.</summary>
    /// <param name="profile">The actor profile.</param>
    /// <returns>The expected base.</returns>
    private static JsonObject ExpectedBase(string profile)
    {
        var result = ExpectedTypeEnvelope(BaseTypeFlags, "System.Object");
        result["publicProtectedFieldCount"] = 0;
        result["publicProtectedMethodCount"] = 1;
        result["publicProtectedPropertyCount"] = 1;
        var getterBody = profile switch
        {
            "ref" => ReferenceThrowBody(),
            "runtime" => RuntimeBaseGetterBody(),
            _ => CandidateBaseGetterBody(),
        };
        result[VisualGetterKey] = ExpectedMethod(GetVisualHitName, PublicGetterFlags, DependencyObjectName, [], getterBody);
        result[VisualPropertyKey] = ExpectedProperty(VisualHitName, DependencyObjectName, GetVisualHitName);
        result[VisualConstructorKey] = profile switch
        {
            "ref" => null,
            "runtime" => ExpectedMethod(
                ConstructorName,
                InternalConstructorFlags,
                SystemVoid,
                [ExpectedParameter(VisualHitParameter, DependencyObjectName, 1)],
                RuntimeBaseConstructorBody()),
            _ => ExpectedBaseSeam(),
        };
        result["parameterlessConstructor"] = profile == CandidateProfile
            ? ExpectedMethod(ConstructorName, InternalConstructorFlags, SystemVoid, [], ParameterlessBaseConstructorBody())
            : null;
        if (profile == CandidateProfile)
        {
            result[AttributeCountKey] = PairCount;
            result[VisualGetterKey]![AttributeCountKey] = 1;
            result[VisualPropertyKey]![AttributeCountKey] = 1;
            result[VisualConstructorKey]![AttributeCountKey] = 1;
        }

        return result;
    }

    /// <summary>Builds a type envelope with all prohibited counts at zero.</summary>
    /// <param name="flags">The type flags.</param>
    /// <param name="baseType">The base type.</param>
    /// <returns>The expected envelope.</returns>
    private static JsonObject ExpectedTypeEnvelope(int flags, string baseType)
    {
        return new JsonObject
        {
            [nameof(flags)] = flags,
            [nameof(baseType)] = baseType,
            ["interfaceCount"] = 0,
            [GenericParameterCountKey] = 0,
            [AttributeCountKey] = 0,
            ["eventCount"] = 0,
            ["nestedTypeCount"] = 0,
            ["methodImplementationCount"] = 0,
        };
    }

    /// <summary>Builds one expected method.</summary>
    /// <param name="name">The method name.</param>
    /// <param name="flags">The method flags.</param>
    /// <param name="returnType">The return type.</param>
    /// <param name="parameters">The parameter contract.</param>
    /// <param name="body">The exact normalized body.</param>
    /// <returns>The expected method.</returns>
    private static JsonObject ExpectedMethod(
        string name,
        int flags,
        string returnType,
        JsonArray parameters,
        JsonArray body)
    {
        return new JsonObject
        {
            [nameof(name)] = name,
            [nameof(flags)] = flags,
            ["implementationFlags"] = 0,
            [nameof(returnType)] = returnType,
            [GenericParameterCountKey] = 0,
            [AttributeCountKey] = 0,
            ["returnAttributeCount"] = 0,
            [nameof(parameters)] = parameters,
            [nameof(body)] = body,
        };
    }

    /// <summary>Builds one expected parameter.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="type">The parameter type.</param>
    /// <param name="sequence">The one-based sequence.</param>
    /// <returns>The expected parameter.</returns>
    private static JsonObject ExpectedParameter(string name, string type, int sequence)
    {
        return new JsonObject
        {
            [nameof(name)] = name,
            [nameof(sequence)] = sequence,
            [FlagsKey] = 0,
            [nameof(type)] = type,
            [AttributeCountKey] = 0,
            ["hasDefault"] = false,
        };
    }

    /// <summary>Builds one expected getter-only property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="type">The property type.</param>
    /// <param name="getter">The getter name.</param>
    /// <returns>The expected property.</returns>
    private static JsonObject ExpectedProperty(string name, string type, string getter)
    {
        return new JsonObject
        {
            [nameof(name)] = name,
            [FlagsKey] = 0,
            [nameof(type)] = type,
            ["parameterCount"] = 0,
            [nameof(getter)] = getter,
            ["setter"] = null,
            ["otherAccessorCount"] = 0,
            [AttributeCountKey] = 0,
        };
    }

    /// <summary>Builds the expected mutable detail field.</summary>
    /// <param name="name">The field name.</param>
    /// <param name="type">The field type.</param>
    /// <returns>The expected field.</returns>
    private static JsonObject ExpectedField(string name, string type)
    {
        return new JsonObject
        {
            [nameof(name)] = name,
            [FlagsKey] = 1,
            [nameof(type)] = type,
            [AttributeCountKey] = 0,
        };
    }

    /// <summary>Builds the exact candidate base seam.</summary>
    /// <returns>The expected seam.</returns>
    private static JsonObject ExpectedBaseSeam()
    {
        var result = ExpectedMethod(
            ConstructorName,
            InternalConstructorFlags,
            SystemVoid,
            [ExpectedParameter(VisualHitParameter, DependencyObjectName, 1)],
            CandidateBaseConstructorBody());
        result[AttributeCountKey] = 1;
        return result;
    }
}

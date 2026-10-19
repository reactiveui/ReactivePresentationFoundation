// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json.Nodes;

namespace GeometryHitTestResultParity.MetadataInspector;

/// <summary>Reads exact metadata and symbolic IL without loading inspected assemblies.</summary>
internal static partial class Inspector
{
    /// <summary>The normalized type-entity prefix.</summary>
    private const string TypeSymbolPrefix = "type:";

    /// <summary>The metadata token for the assembly-definition row.</summary>
    private const int AssemblyDefinitionToken = 0x20000001;

    /// <summary>A guaranteed absent metadata name.</summary>
    private const string MissingName = "Missing";

    /// <summary>Verifies every serialized contract leaf through exact comparison.</summary>
    /// <param name="contract">The actual selected contract.</param>
    /// <param name="gates">The verification gates.</param>
    /// <returns>True when the contract is exact.</returns>
    private static bool Verify(JsonObject contract, out JsonArray gates)
    {
        var profile = contract[ProfileKey]?.GetValue<string>()
            ?? throw new InvalidDataException("Contract profile is missing.");
        ValidateProfile(profile);
        var expected = ExpectedContract(profile);
        var exact = JsonNode.DeepEquals(contract, expected);
        gates = new JsonArray
        {
            new JsonObject
            {
                ["name"] = "exact-selected-metadata-and-symbolic-il",
                ["passed"] = exact,
                ["actual"] = contract.DeepClone(),
                [nameof(expected)] = expected,
            },
        };
        return exact;
    }

    /// <summary>Tests that every leaf mutation is rejected by Verify.</summary>
    /// <param name="contract">The passing candidate contract.</param>
    /// <returns>True when every mutation is rejected.</returns>
    private static bool EveryLeafMutationDetected(JsonObject contract)
    {
        var paths = new List<string[]>();
        CollectLeaves(contract, [], paths);
        var allRejected = paths.Count > 0;

        foreach (var path in paths)
        {
            var mutant = contract.DeepClone().AsObject();
            MutateLeaf(mutant, path);
            try
            {
                allRejected &= !Verify(mutant, out _);
            }
            catch (ArgumentOutOfRangeException)
            {
                // A profile mutation is rejected before expected-contract construction.
            }
        }

        return allRejected;
    }

    /// <summary>Adds explicit same-behavior and control-flow IL mutations.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="contract">The passing candidate contract.</param>
    private static void AddIlMutationTests(JsonArray tests, JsonObject contract)
    {
        AddBodyMutationTest(tests, contract, "negative.il.nop", CarrierKey, VisualGetterKey, "nop", false);
        AddBodyMutationTest(tests, contract, "negative.il.dup", CarrierKey, VisualGetterKey, "dup", true);
        AddBodyMutationTest(tests, contract, "negative.il.pop", CarrierKey, VisualGetterKey, "pop", true);
        AddBodyMutationTest(tests, contract, "negative.il.branch-next", CarrierKey, VisualGetterKey, "br:next", true);
        AddBodyMutationTest(
            tests,
            contract,
            "negative.il.second-store",
            CarrierKey,
            ConstructorKey,
            $"stfld:field:System.Windows.Media.GeometryHitTestResult::_intersectionDetail:{DetailName}",
            true);
        AddBodyMutationTest(
            tests,
            contract,
            "negative.il.base-extra-call",
            "base",
            VisualConstructorKey,
            "call:method:System.GC::Collect()->System.Void",
            true);
    }

    /// <summary>Mutates one exact body and requires the verifier to reject it.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="contract">The passing candidate contract.</param>
    /// <param name="name">The test name.</param>
    /// <param name="typeKey">The selected type key.</param>
    /// <param name="methodKey">The selected method key.</param>
    /// <param name="instruction">The inserted instruction.</param>
    /// <param name="meaningful">Whether the instruction is semantically meaningful.</param>
    private static void AddBodyMutationTest(
        JsonArray tests,
        JsonObject contract,
        string name,
        string typeKey,
        string methodKey,
        string instruction,
        bool meaningful)
    {
        var mutant = contract.DeepClone().AsObject();
        var body = mutant[typeKey]![methodKey]!["body"]!.AsArray();
        body.Insert(body.Count - 1, instruction);
        var rejected = !Verify(mutant, out _);
        AddTest(tests, name, rejected, meaningful ? "meaningful" : "normalization guard");
    }

    /// <summary>Runs deterministic decoder positive and negative cases.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddDecoderTests(JsonArray tests)
    {
        using var stream = File.OpenRead(typeof(Inspector).Assembly.Location);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var provider = new TypeProvider(reader);
        var simple = Decode(reader, [0x16, 0x2a], provider);
        AddTest(tests, "decoder.inline-none", simple.Count == 2);
        AddTest(tests, "decoder.accepts-valid", !DecoderRejects(reader, provider, [0x2a]));
        AddTest(tests, "decoder.nop-normalized", Decode(reader, [0x00], provider).Count == 0);
        AddTest(tests, "decoder.prefixed-opcode", Decode(reader, [0xfe, 0x01, 0x2a], provider).Count == 2);
        AddOperandTests(tests, reader, provider);
        AddNormalizationTests(tests);
        AddEntityTests(tests, reader, provider);
        AddTest(tests, "decoder.truncated-prefix", DecoderRejects(reader, provider, [0xfe]));
        AddTest(tests, "decoder.unknown-opcode", DecoderRejects(reader, provider, [0xf0]));
        AddTest(tests, "decoder.truncated-inline-i", DecoderRejects(reader, provider, [0x20, 0x01]));
        AddTest(tests, "decoder.negative-switch", DecoderRejects(reader, provider, [0x45, 0xff, 0xff, 0xff, 0xff]));
        AddTest(tests, "decoder.truncated-switch", DecoderRejects(reader, provider, [0x45, 0x01, 0x00, 0x00, 0x00]));
        AddTest(tests, "decoder.invalid-type-handle", RejectsBadImage(
            () => provider.GetTypeName(MetadataTokens.EntityHandle(AssemblyDefinitionToken))));
        AddTest(tests, "decoder.invalid-entity-handle", RejectsBadImage(
            () => Entity(reader, provider, MetadataTokens.EntityHandle(AssemblyDefinitionToken))));
        AddTest(tests, "decoder.unsupported-operand", RejectsBadImage(
            () => ReadTestOperand(reader, provider, (OperandType)int.MaxValue, [])));
        AddTest(tests, "decoder.negative-range", RejectsBadImage(static () => Require([], 0, -1)));
        AddTest(tests, "decoder.oversize-range", RejectsBadImage(static () => Require([], 0, 1)));
        AddTest(tests, "decoder.offset-range", RejectsBadImage(static () => Require([0], PairCount, 0)));
        AddTest(tests, "decoder.null-opcode-name", RejectsBadImage(
            static () => NormalizeInstruction(default, null)));
        AddTest(tests, "decoder.accepting-wrapper", !RejectsBadImage(static () => Require([], 0, 0)));
    }

    /// <summary>Exercises every supported operand representation.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    private static void AddOperandTests(JsonArray tests, MetadataReader reader, TypeProvider provider)
    {
        AddTest(tests, "operand.none", ReadTestOperand(reader, provider, OperandType.InlineNone, []) is null);
        AddTest(tests, "operand.sbyte", ReadTestOperand(reader, provider, OperandType.ShortInlineI, [0xff]) == "-1");
        AddTest(tests, "operand.int32", ReadTestOperand(reader, provider, OperandType.InlineI, [1, 0, 0, 0]) == "1");
        AddTest(tests, "operand.int64", ReadTestOperand(reader, provider, OperandType.InlineI8, [1, 0, 0, 0, 0, 0, 0, 0]) == "1");
        AddTest(tests, "operand.single", ReadTestOperand(reader, provider, OperandType.ShortInlineR, [0, 0, 0x80, 0x3f]) == "1");
        AddTest(tests, "operand.double", ReadTestOperand(reader, provider, OperandType.InlineR, [0, 0, 0, 0, 0, 0, 0xf0, 0x3f]) == "1");
        AddTest(tests, "operand.byte", ReadTestOperand(reader, provider, OperandType.ShortInlineVar, [1]) == "1");
        AddTest(tests, "operand.uint16", ReadTestOperand(reader, provider, OperandType.InlineVar, [1, 0]) == "1");
        AddTest(tests, "operand.short-branch", ReadTestOperand(reader, provider, OperandType.ShortInlineBrTarget, [1]) == "2");
        AddTest(tests, "operand.branch", ReadTestOperand(reader, provider, OperandType.InlineBrTarget, [1, 0, 0, 0]) == "5");
        AddTest(tests, "operand.switch-empty", ReadTestOperand(reader, provider, OperandType.InlineSwitch, [0, 0, 0, 0])!.Length == 0);
        AddTest(tests, "operand.switch", ReadTestOperand(reader, provider, OperandType.InlineSwitch, [1, 0, 0, 0, 1, 0, 0, 0]) == "9");
        AddTest(tests, "operand.string", ReadTestOperand(reader, provider, OperandType.InlineString, [1, 0, 0, 0])!.StartsWith("str:", StringComparison.Ordinal));
        var typeToken = MetadataTokens.GetToken(FirstTypeDefinition());
        AddTest(tests, "operand.entity", ReadTestOperand(reader, provider, OperandType.InlineType, Bytes(typeToken))!.StartsWith(TypeSymbolPrefix, StringComparison.Ordinal));
    }

    /// <summary>Exercises every explicit instruction normalization rule.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddNormalizationTests(JsonArray tests)
    {
        foreach (var operation in OpCodesByValue.Values)
        {
            _ = NormalizeInstruction(operation, "4");
        }

        AddTest(tests, "normalize.ldarg0", NormalizeInstruction(OpCodes.Ldarg_0, null) == LoadArgumentZero);
        AddTest(tests, "normalize.ldarg1", NormalizeInstruction(OpCodes.Ldarg_1, null) == LoadArgumentOne);
        AddTest(tests, "normalize.ldarg2", NormalizeInstruction(OpCodes.Ldarg_2, null) == "ldarg:2");
        AddTest(tests, "normalize.ldarg3", NormalizeInstruction(OpCodes.Ldarg_3, null) == "ldarg:3");
        AddTest(tests, "normalize.ldarg.s", NormalizeInstruction(OpCodes.Ldarg_S, "4") == "ldarg:4");
        AddTest(tests, "normalize.ldarg", NormalizeInstruction(OpCodes.Ldarg, "4") == "ldarg:4");
        AddTest(tests, "normalize.ldarga.s", NormalizeInstruction(OpCodes.Ldarga_S, "4") == "ldarga:4");
        AddTest(tests, "normalize.ldarga", NormalizeInstruction(OpCodes.Ldarga, "4") == "ldarga:4");
        AddTest(tests, "normalize.starg.s", NormalizeInstruction(OpCodes.Starg_S, "4") == "starg:4");
        AddTest(tests, "normalize.starg", NormalizeInstruction(OpCodes.Starg, "4") == "starg:4");
        AddTest(tests, "normalize.br.s", NormalizeInstruction(OpCodes.Br_S, "4") == "br:4");
        AddTest(tests, "normalize.br", NormalizeInstruction(OpCodes.Br, "4") == "br:4");
        AddTest(tests, "normalize.brtrue.s", NormalizeInstruction(OpCodes.Brtrue_S, "4") == "brtrue:4");
        AddTest(tests, "normalize.brtrue", NormalizeInstruction(OpCodes.Brtrue, "4") == "brtrue:4");
        AddTest(tests, "normalize.brfalse.s", NormalizeInstruction(OpCodes.Brfalse_S, "4") == "brfalse:4");
        AddTest(tests, "normalize.brfalse", NormalizeInstruction(OpCodes.Brfalse, "4") == "brfalse:4");
        AddTest(tests, "normalize.default-none", NormalizeInstruction(OpCodes.Ret, null) == "ret");
        AddTest(tests, "normalize.default-operand", NormalizeInstruction(OpCodes.Ldc_I4, "4") == "ldc.i4:4");
    }

    /// <summary>Exercises every supported metadata entity symbol.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    private static void AddEntityTests(JsonArray tests, MetadataReader reader, TypeProvider provider)
    {
        AddTest(tests, "entity.type-definition", Entity(reader, provider, FirstTypeDefinition()).StartsWith(TypeSymbolPrefix, StringComparison.Ordinal));
        AddTest(tests, "entity.type-reference", Entity(reader, provider, FirstTypeReference()).StartsWith(TypeSymbolPrefix, StringComparison.Ordinal));
        AddTest(tests, "entity.type-specification", Entity(reader, provider, MetadataTokens.TypeSpecificationHandle(1)).StartsWith(TypeSymbolPrefix, StringComparison.Ordinal));
        AddTest(tests, "entity.field", Entity(reader, provider, FirstFieldDefinition()).StartsWith("field:", StringComparison.Ordinal));
        AddTest(tests, "entity.method", Entity(reader, provider, FirstMethodDefinition()).StartsWith("method:", StringComparison.Ordinal));
        AddTest(tests, "entity.member-field", Entity(reader, provider, FindMemberReference(reader, MemberReferenceKind.Field)).StartsWith("field:", StringComparison.Ordinal));
        AddTest(tests, "entity.member-method", Entity(reader, provider, FindMemberReference(reader, MemberReferenceKind.Method)).StartsWith("method:", StringComparison.Ordinal));
        AddTest(tests, "entity.member-missing", RejectsInvalidData(
            () => FindMemberReference(reader, (MemberReferenceKind)int.MaxValue)));
        AddTest(tests, "entity.method-specification", Entity(reader, provider, MetadataTokens.MethodSpecificationHandle(1)).StartsWith("methodspec:", StringComparison.Ordinal));
        AddTest(tests, "entity.standalone", Entity(reader, provider, MetadataTokens.StandaloneSignatureHandle(1)).StartsWith("standalone:", StringComparison.Ordinal));
    }

    /// <summary>Exercises every signature-provider representation.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddTypeProviderTests(JsonArray tests)
    {
        using var stream = File.OpenRead(typeof(Inspector).Assembly.Location);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var provider = new TypeProvider(reader);
        AddTest(tests, "provider.array", provider.GetArrayType("T", new(PairCount, [], [])) == "T[,]");
        AddTest(tests, "provider.by-ref", provider.GetByReferenceType("T") == "T&");
        AddTest(tests, "provider.function-pointer", provider.GetFunctionPointerType(new(default, "R", 0, 0, ["P"])) == "methodptrR(P)");
        AddTest(tests, "provider.generic", provider.GetGenericInstantiation("G`1", ["T"]) == "G<T>");
        AddTest(tests, "provider.generic-unmarked", provider.GetGenericInstantiation("G", ["T"]) == "G<T>");
        AddTest(tests, "provider.method-parameter", provider.GetGenericMethodParameter(null, 1) == "!!1");
        AddTest(tests, "provider.type-parameter", provider.GetGenericTypeParameter(null, 1) == "!1");
        AddTest(tests, "provider.modreq", provider.GetModifiedType("M", "T", true) == "T modreq(M)");
        AddTest(tests, "provider.modopt", provider.GetModifiedType("M", "T", false) == "T modopt(M)");
        AddTest(tests, "provider.pinned", provider.GetPinnedType("T") == "T pinned");
        AddTest(tests, "provider.pointer", provider.GetPointerType("T") == "T*");
        AddPrimitiveTests(tests, provider);
        AddTest(tests, "provider.sz-array", provider.GetSZArrayType("T") == "T[]");
        AddTest(tests, "provider.definition", provider.GetTypeName(FirstTypeDefinition()).Length > 0);
        AddTest(tests, "provider.reference", provider.GetTypeName(FirstTypeReference()).Length > 0);
        AddTest(tests, "provider.specification", provider.GetTypeName(MetadataTokens.TypeSpecificationHandle(1)).Length > 0);
    }

    /// <summary>Exercises every primitive signature type.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="provider">The type provider.</param>
    private static void AddPrimitiveTests(JsonArray tests, TypeProvider provider)
    {
        foreach (var code in Enum.GetValues<PrimitiveTypeCode>())
        {
            AddTest(tests, $"provider.primitive.{code}", provider.GetPrimitiveType(code).StartsWith("System.", StringComparison.Ordinal));
        }

        AddTest(tests, "provider.primitive-invalid", RejectsBadImage(
            () => provider.GetPrimitiveType((PrimitiveTypeCode)byte.MaxValue)));
    }

    /// <summary>Exercises metadata support helpers and their rejecting branches.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="candidatePath">The candidate assembly.</param>
    private static void AddSupportTests(JsonArray tests, string candidatePath)
    {
        using var stream = File.OpenRead(candidatePath);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var provider = new TypeProvider(reader);
        var baseDefinition = reader.GetTypeDefinition(FindType(reader, BaseName));
        AddTest(tests, "support.find-type-missing", RejectsInvalidData(
            () => FindType(reader, $"{MissingName}.Type")));
        AddTest(tests, "support.find-reference-missing", RejectsInvalidData(
            () => FindTypeReferenceScope(reader, $"{MissingName}.Type")));
        AddTest(tests, "support.required-method-missing", RejectsInvalidData(
            () => ReadRequiredMethod(reader, pe, provider, baseDefinition, MissingName, [])));
        AddTest(tests, "support.required-property-missing", RejectsInvalidData(
            () => ReadRequiredProperty(reader, provider, baseDefinition, MissingName)));
        AddTest(tests, "support.required-field-missing", RejectsInvalidData(
            () => ReadRequiredField(reader, provider, baseDefinition, MissingName)));
        AddTest(tests, "support.try-method-missing", TryReadMethod(
            reader,
            pe,
            provider,
            baseDefinition,
            MissingName,
            []) is null);
        AddTest(tests, "support.verify-missing-profile", RejectsInvalidData(
            static () => Verify([], out _)));
        AddTest(tests, "support.empty-leaf-set", !EveryLeafMutationDetected([]));
        AddTest(tests, "support.accepting-wrapper", !RejectsInvalidData(static () => _ = 1));
        AddVisibilityTests(tests, reader, baseDefinition);
        AddScopeTests(tests, reader);
        AddComparisonTests(tests);
        AddPublicKeyTests(tests);
        AddJsonTests(tests);
        AddEnvelopeTests(tests);
    }

    /// <summary>Exercises accessibility helpers.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="definition">The base type definition.</param>
    private static void AddVisibilityTests(
        JsonArray tests,
        MetadataReader reader,
        TypeDefinition definition)
    {
        AddTest(tests, "support.visible.family", IsVisible(FamilyAccessibility));
        AddTest(tests, "support.visible.family-or-assembly", IsVisible(FamilyOrAssemblyAccessibility));
        AddTest(tests, "support.visible.public", IsVisible(PublicAccessibility));
        AddTest(tests, "support.visible.private", !IsVisible(1));
        AddTest(tests, "support.visible.nil", !IsVisibleMethod(reader, default));
        var property = reader.GetPropertyDefinition(FirstProperty(definition));
        AddTest(tests, "support.visible.property", HasVisibleAccessor(reader, property));
    }

    /// <summary>Exercises resolution-scope symbols and rejection.</summary>
    /// <param name="tests">The test results.</param>
    /// <param name="reader">The metadata reader.</param>
    private static void AddScopeTests(JsonArray tests, MetadataReader reader)
    {
        AddTest(tests, "support.scope.assembly", Scope(reader, MetadataTokens.AssemblyReferenceHandle(1)).StartsWith("assembly:", StringComparison.Ordinal));
        AddTest(tests, "support.scope.module", Scope(reader, MetadataTokens.EntityHandle(1)).StartsWith("module:", StringComparison.Ordinal));
        AddTest(tests, "support.scope.type", Scope(reader, MetadataTokens.TypeReferenceHandle(1)).StartsWith(TypeSymbolPrefix, StringComparison.Ordinal));
        using var stream = File.OpenRead(typeof(object).Assembly.Location);
        using var pe = new PEReader(stream);
        var coreReader = pe.GetMetadataReader();
        AddTest(tests, "support.scope.module-reference", Scope(coreReader, MetadataTokens.ModuleReferenceHandle(1)).StartsWith("module-ref:", StringComparison.Ordinal));
        AddTest(tests, "support.scope.invalid", RejectsBadImage(
            () => Scope(reader, MetadataTokens.EntityHandle(AssemblyDefinitionToken))));
    }

    /// <summary>Exercises exact parameter comparisons and optional names.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddComparisonTests(JsonArray tests)
    {
        AddTest(tests, "support.parameters.equal", ParameterTypesEqual(["A"], ["A"]));
        AddTest(tests, "support.parameters.length", !ParameterTypesEqual(["A"], []));
        AddTest(tests, "support.parameters.value", !ParameterTypesEqual(["A"], ["B"]));
        AddTest(tests, "support.full-name.empty", FullName(string.Empty, "A") == "A");
        AddTest(tests, "support.full-name.namespace", FullName("N", "A") == "N.A");
    }

    /// <summary>Exercises valid and invalid public-key checks.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddPublicKeyTests(JsonArray tests)
    {
        AddTest(tests, "support.public-key.short", PublicKeyToken([]) == "invalid");
        var wrong = Convert.FromHexString(FullPublicKey);
        wrong[0]++;
        AddTest(tests, "support.public-key.value", PublicKeyToken(wrong) == "invalid");
    }

    /// <summary>Exercises nullable JSON traversal and failing aggregate checks.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddJsonTests(JsonArray tests)
    {
        var leaves = new List<string[]>();
        CollectLeaves(
            new JsonObject
            {
                ["null"] = null,
                ["array"] = new JsonArray(null, JsonValue.Create(1)),
            },
            [],
            leaves);
        AddTest(tests, "support.null-leaves", leaves.Count == 1);
        var failures = new JsonArray
        {
            new JsonObject
            {
                ["passed"] = false,
            },
        };
        AddTest(tests, "support.aggregate-failure", !AllTestsPass(failures));
        AddTest(tests, "support.aggregate-null", !AllTestsPass(new((JsonNode?)null)));
        AddTest(tests, "support.aggregate-missing", !AllTestsPass(new(new JsonObject())));
        AddTest(tests, "support.empty-sort", Sort([]).Count == 0);
    }

    /// <summary>Exercises nested-type and method-implementation envelope loops.</summary>
    /// <param name="tests">The test results.</param>
    private static void AddEnvelopeTests(JsonArray tests)
    {
        using var stream = File.OpenRead(typeof(Inspector).Assembly.Location);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var provider = new TypeProvider(reader);
        var definition = reader.GetTypeDefinition(FindType(
            reader,
            "GeometryHitTestResultParity.MetadataInspector.Inspector"));
        var envelope = ReadTypeEnvelope(provider, definition);
        AddTest(tests, "support.nested-type", envelope["nestedTypeCount"]!.GetValue<int>() > 0);
        var program = reader.GetTypeDefinition(FindType(reader, nameof(Program)));
        AddTest(tests, "support.property-missing", RejectsInvalidData(() => FirstProperty(program)));
        var visibleFixture = reader.GetTypeDefinition(FindType(
            reader,
            nameof(VisibilityFixture)));
        AddTest(tests, "support.visible-field", ReadVisibleFields(reader, provider, visibleFixture).Count == 1);
        var explicitFixture = reader.GetTypeDefinition(FindType(
            reader,
            nameof(ExplicitDisposable)));
        var explicitEnvelope = ReadTypeEnvelope(provider, explicitFixture);
        AddTest(tests, "support.method-implementation", explicitEnvelope["methodImplementationCount"]!.GetValue<int>() == 1);
        var returnAttributed = ReadRequiredMethod(
            reader,
            pe,
            provider,
            explicitFixture,
            nameof(ExplicitDisposable.ReturnAttributed),
            []);
        AddTest(tests, "support.return-attribute", returnAttributed["returnAttributeCount"]!.GetValue<int>() == 1);
        _ = ExplicitDisposable.ReturnAttributed();
        ((IDisposable)new ExplicitDisposable()).Dispose();
    }

    /// <summary>Gets the first property declared by a type.</summary>
    /// <param name="definition">The type definition.</param>
    /// <returns>The first property handle.</returns>
    private static PropertyDefinitionHandle FirstProperty(TypeDefinition definition)
    {
        var enumerator = definition.GetProperties().GetEnumerator();
        if (!enumerator.MoveNext())
        {
            throw new InvalidDataException("The selected type has no properties.");
        }

        return enumerator.Current;
    }

    /// <summary>Reads one operand from a fresh zero offset.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="operandType">The operand type.</param>
    /// <param name="bytes">The operand bytes.</param>
    /// <returns>The normalized operand.</returns>
    private static string? ReadTestOperand(
        MetadataReader reader,
        TypeProvider provider,
        OperandType operandType,
        byte[] bytes)
    {
        var offset = 0;
        return ReadOperand(reader, provider, operandType, bytes, ref offset);
    }

    /// <summary>Returns little-endian bytes for one metadata token.</summary>
    /// <param name="value">The token.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Bytes(int value)
    {
        return BitConverter.GetBytes(value);
    }

    /// <summary>Gets the first type-definition handle.</summary>
    /// <returns>The first handle.</returns>
    private static TypeDefinitionHandle FirstTypeDefinition()
    {
        return MetadataTokens.TypeDefinitionHandle(1);
    }

    /// <summary>Gets the first type-reference handle.</summary>
    /// <returns>The first handle.</returns>
    private static TypeReferenceHandle FirstTypeReference()
    {
        return MetadataTokens.TypeReferenceHandle(1);
    }

    /// <summary>Gets the first field-definition handle.</summary>
    /// <returns>The first handle.</returns>
    private static FieldDefinitionHandle FirstFieldDefinition()
    {
        return MetadataTokens.FieldDefinitionHandle(1);
    }

    /// <summary>Gets the first method-definition handle.</summary>
    /// <returns>The first handle.</returns>
    private static MethodDefinitionHandle FirstMethodDefinition()
    {
        return MetadataTokens.MethodDefinitionHandle(1);
    }

    /// <summary>Finds the first member reference of one kind.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="kind">The member kind.</param>
    /// <returns>The matching handle.</returns>
    private static MemberReferenceHandle FindMemberReference(MetadataReader reader, MemberReferenceKind kind)
    {
        foreach (var handle in reader.MemberReferences)
        {
            if (reader.GetMemberReference(handle).GetKind() == kind)
            {
                return handle;
            }
        }

        throw new InvalidDataException($"No {kind} member reference exists in the inspector.");
    }

    /// <summary>Tests whether one action rejects malformed metadata or IL.</summary>
    /// <param name="action">The rejecting action.</param>
    /// <returns>True when it rejects the input.</returns>
    private static bool RejectsBadImage(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (BadImageFormatException)
        {
            return true;
        }
    }

    /// <summary>Tests whether one action rejects invalid selected metadata.</summary>
    /// <param name="action">The rejecting action.</param>
    /// <returns>True when it rejects the input.</returns>
    private static bool RejectsInvalidData(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidDataException)
        {
            return true;
        }
    }

    /// <summary>Tests whether malformed IL is rejected.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The type provider.</param>
    /// <param name="bytes">The malformed body.</param>
    /// <returns>True when decoding fails.</returns>
    private static bool DecoderRejects(MetadataReader reader, TypeProvider provider, byte[] bytes)
    {
        try
        {
            _ = Decode(reader, bytes, provider);
            return false;
        }
        catch (BadImageFormatException)
        {
            return true;
        }
    }

    /// <summary>A metadata fixture with a visible literal field.</summary>
    private readonly struct VisibilityFixture
    {
        /// <summary>The visible literal.</summary>
        public const int Value = 0;
    }

    /// <summary>A metadata fixture with an explicit method implementation.</summary>
    private sealed class ExplicitDisposable : IDisposable
    {
        /// <summary>Provides one return-parameter custom attribute.</summary>
        /// <returns>An attributed nonnull value.</returns>
        [return: System.Diagnostics.CodeAnalysis.NotNull]
        internal static string ReturnAttributed()
        {
            return string.Empty;
        }

        /// <summary>Provides one explicit MethodImpl row.</summary>
        void IDisposable.Dispose()
        {
        }
    }
}

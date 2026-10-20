// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using Mono.Cecil;
using Mono.Cecil.Cil;
using CoverageMutatorProgram = BitmapMetadataBlob.CoverageMutation.Program;
using MetadataInspectorProgram = BitmapMetadataBlob.MetadataInspection.Program;
using NegativeControlsProgram = BitmapMetadataBlob.NegativeControls.Program;

namespace BitmapMetadataBlob.ToolCoverage;

/// <summary>Exercises every reviewed success and failure path in the three console tools.</summary>
[SuppressMessage("Performance", "PSH1000", Justification = "Expected-exception cases capture their sealed temporary paths.")]
[SuppressMessage("StyleSharp", "SST1471", Justification = "Exit codes and metadata probe values are fixed scenario expectations.")]
[SuppressMessage("StyleSharp", "SST1486", Justification = "Repeated scenario labels preserve direct correspondence with the command contracts.")]
[SuppressMessage("StyleSharp", "SST1523", Justification = "The inspector helper inventory remains together so every effective metadata path is reviewable.")]
[SuppressMessage("StyleSharp", "SST2202", Justification = "Explicit Cecil probe types make the synthetic metadata cases reviewable.")]
[SuppressMessage("Documentation", "SST1600", Justification = "Private scenario helpers are described by the reviewed case inventory.")]
public sealed class Scenarios
{
    /// <summary>The invalid command-line usage exit.</summary>
    private const int UsageErrorExitCode = 2;

    /// <summary>The zero-hit coverage mutation name.</summary>
    private const string ZeroHits = "zero-hits";

    /// <summary>The scalar operand used to force a non-macro IL value.</summary>
    private const int ScalarOperand = 123_456;

    /// <summary>Every sealed source mutation.</summary>
    private static readonly string[] Mutations =
    [
        "sealed-type",
        "renamed-parameter",
        "clone-on-input",
        "return-identity",
        "null-guard",
        "null-as-empty",
        "readonly-field",
        "remove-internal-getter",
        "internal-clone",
        "extra-public-member",
        "virtual-getter",
        "nullable-contract",
        "renamed-field",
        "emitted-suppression",
    ];

    /// <summary>Runs all tool scenarios in one collector process.</summary>
    [TUnit.Core.Test]
    public void CoverEveryReviewedScenario()
    {
        var sourcePath = Environment.GetEnvironmentVariable("RPF_BITMAP_SOURCE")
            ?? throw new InvalidOperationException("RPF_BITMAP_SOURCE is required.");
        var temp = Path.Combine(Path.GetTempPath(), $"bitmap-metadata-blob-tool-coverage-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(temp);

        try
        {
            RunNegativeControls(temp, sourcePath);
            RunCoverageMutator(temp);
            RunMetadataInspector(temp);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    private static void RunNegativeControls(string temp, string sourcePath)
    {
        Require(NegativeControlsProgram.Main([]) == UsageErrorExitCode, "NegativeControls usage exit");
        foreach (var mutation in Mutations)
        {
            var output = Path.Combine(temp, $"{mutation}.cs");
            Require(NegativeControlsProgram.Main([sourcePath, output, mutation]) == 0, $"NegativeControls {mutation} exit");
            Require(File.Exists(output), $"NegativeControls {mutation} output");
        }

        ExpectThrows<ArgumentException>(() => NegativeControlsProgram.Main([sourcePath, Path.Combine(temp, "unknown.cs"), "unknown"]));
        var missing = Path.Combine(temp, "missing-anchor.cs");
        File.WriteAllText(missing, "no mutation anchor");
        ExpectThrows<InvalidOperationException>(() => NegativeControlsProgram.Main([missing, Path.Combine(temp, "missing-output.cs"), "sealed-type"]));
        var duplicate = Path.Combine(temp, "duplicate-anchor.cs");
        File.WriteAllText(duplicate, "public class BitmapMetadataBlob public class BitmapMetadataBlob");
        ExpectThrows<InvalidOperationException>(() => NegativeControlsProgram.Main([duplicate, Path.Combine(temp, "duplicate-output.cs"), "sealed-type"]));
    }

    private static void RunCoverageMutator(string temp)
    {
        Require(CoverageMutatorProgram.Main([]) == UsageErrorExitCode, "CoverageMutator usage exit");
        var positive = Path.Combine(temp, "positive.xml");
        File.WriteAllText(positive, """
            <?xml version="1.0" encoding="utf-8"?>
            <coverage><packages><package><classes>
              <class />
              <class filename="other.cs"><lines><line number="1" hits="1" /></lines></class>
              <class filename="src/RPF.PresentationCore/Media/Imaging/BitmapMetadataBlob.cs"><lines>
                <line number="1" hits="1" branch="false" />
                <line number="2" hits="1" branch="invalid" />
                <line number="2" hits="1" branch="true" condition-coverage="100% (2/2)" />
              </lines></class>
            </classes></package></packages></coverage>
            """);
        Require(
            CoverageMutatorProgram.Main(
                [positive, Path.Combine(temp, "zero.xml"), "src\\RPF.PresentationCore/Media/Imaging/BitmapMetadataBlob.cs", ZeroHits]) == 0,
            "CoverageMutator zero-hits exit");
        Require(
            CoverageMutatorProgram.Main(
                [positive, Path.Combine(temp, "removed.xml"), "src/RPF.PresentationCore/Media/Imaging/BitmapMetadataBlob.cs", "remove-classes"]) == 0,
            "CoverageMutator remove-classes exit");
        ExpectThrows<InvalidOperationException>(
            () => CoverageMutatorProgram.Main([positive, Path.Combine(temp, "unmatched.xml"), "missing.cs", ZeroHits]));

        var noLines = Path.Combine(temp, "no-lines.xml");
        File.WriteAllText(noLines, "<coverage><class filename=\"selected.cs\" /></coverage>");
        ExpectThrows<InvalidOperationException>(
            () => CoverageMutatorProgram.Main([noLines, Path.Combine(temp, "no-lines-output.xml"), "selected.cs", ZeroHits]));
        File.WriteAllText(noLines, "<coverage><class filename=\"selected.cs\"><lines /></class></coverage>");
        ExpectThrows<InvalidOperationException>(
            () => CoverageMutatorProgram.Main([noLines, Path.Combine(temp, "empty-lines-output.xml"), "selected.cs", ZeroHits]));
        ExpectThrows<ArgumentException>(() => CoverageMutatorProgram.Main([positive, Path.Combine(temp, "invalid-mode.xml"), "BitmapMetadataBlob.cs", "invalid"]));

        RunMalformedBranch(temp, null, "missing");
        RunMalformedBranch(temp, "100% (1/2", "missing-close");
        RunMalformedBranch(temp, "100% (1/x)", "invalid-total");
        RunMalformedBranch(temp, "100% (0/0)", "zero-total");
    }

    private static void RunMetadataInspector(string temp)
    {
        Require(MetadataInspectorProgram.Main([]) == UsageErrorExitCode, "MetadataInspector usage exit");
        var missing = Path.Combine(temp, "missing.dll");
        ExpectThrows<FileNotFoundException>(() => MetadataInspectorProgram.Main([missing]));
        var malformed = Path.Combine(temp, "malformed.dll");
        File.WriteAllText(malformed, "not an assembly");
        ExpectThrows<BadImageFormatException>(() => MetadataInspectorProgram.Main([malformed]));
        ExpectThrows<InvalidOperationException>(() => MetadataInspectorProgram.Main([typeof(ModuleDefinition).Assembly.Location]));

        const string referencePath = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll";
        Require(MetadataInspectorProgram.Main([referencePath]) == 0, "MetadataInspector REF exit");
        var fixturePath = CreateInspectorFixture(temp);
        Require(MetadataInspectorProgram.Main([fixturePath]) == 0, "MetadataInspector candidate exit");
        var packagePath = Path.Combine(temp, "package-PresentationCore.dll");
        File.Copy(fixturePath, packagePath);
        Require(MetadataInspectorProgram.Main([packagePath]) == 0, "MetadataInspector package exit");

        const string runtimePackage = "/workspace/scratch/genuine-runtime-nupkg-v3820/microsoft.windowsdesktop.app.runtime.win-x64.10.0.13.nupkg";
        var runtimePath = Path.Combine(temp, "runtime-PresentationCore.dll");
        using (var archive = ZipFile.OpenRead(runtimePackage))
        {
            var entry = archive.GetEntry("runtimes/win-x64/lib/net10.0/PresentationCore.dll")
                ?? throw new InvalidOperationException("Pinned runtime member is absent.");
            entry.ExtractToFile(runtimePath);
        }

        Require(MetadataInspectorProgram.Main([runtimePath]) == 0, "MetadataInspector runtime exit");
        ExerciseInspectorHelpers();
    }

    private static void ExerciseInspectorHelpers()
    {
        using var assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("coverage", new Version(1, 0)), "coverage", ModuleKind.Dll);
        var module = assembly.MainModule;
        var marker = new TypeReference("Coverage", "Marker", module, module);
        var required = new RequiredModifierType(marker, module.TypeSystem.Int32);
        var optional = new OptionalModifierType(marker, required);
        Require(MetadataInspectorProgram.DescribeType(null).Contains("type=-", StringComparison.Ordinal), "null type description");
        Require(MetadataInspectorProgram.DescribeType(optional).Contains("required-modifiers=1;optional-modifiers=1", StringComparison.Ordinal), "modifier counts");
        Require(MetadataInspectorProgram.ModifierCounts(module.TypeSystem.Int32) == (0, 0), "plain modifier counts");
        Require(ReferenceEquals(MetadataInspectorProgram.StripModifiers(optional), module.TypeSystem.Int32), "strip modifiers");
        Require(ReferenceEquals(MetadataInspectorProgram.StripModifiers(module.TypeSystem.Int32), module.TypeSystem.Int32), "strip plain type");
        Require(ReferenceEquals(MetadataInspectorProgram.NamedElement(new ArrayType(module.TypeSystem.Byte)), module.TypeSystem.Byte), "named array element");
        Require(ReferenceEquals(MetadataInspectorProgram.NamedElement(module.TypeSystem.Byte), module.TypeSystem.Byte), "named plain element");
        var moduleReference = new ModuleReference("native");
        var moduleScoped = new TypeReference("Coverage", "Native", module, moduleReference);
        Require(MetadataInspectorProgram.DescribeType(moduleScoped).Contains("ModuleRef:native", StringComparison.Ordinal), "module-reference scope");
        Require(MetadataInspectorProgram.Scope(null) == "-", "null scope");
        Require(MetadataInspectorProgram.Scope(module).StartsWith("ModuleDef:", StringComparison.Ordinal), "module-definition scope");
        Require(MetadataInspectorProgram.Scope(moduleReference) == "ModuleRef:native", "module-reference scope direct");
        Require(MetadataInspectorProgram.Scope(new AssemblyNameReference("scope", new Version(1, 0))).StartsWith("AssemblyRef:", StringComparison.Ordinal), "assembly-reference scope");
        Require(MetadataInspectorProgram.DefaultValue(false, null) == "-", "absent default");
        Require(MetadataInspectorProgram.DefaultValue(true, null) == "null", "null default");
        Require(MetadataInspectorProgram.DefaultValue(true, 7) == "7", "scalar default");
        Require(MetadataInspectorProgram.Hex(null).Length == 0, "null hex value");
        Require(MetadataInspectorProgram.Hex([0xab]) == "ab", "populated hex value");
        Require(MetadataInspectorProgram.TargetFramework(assembly) == "-", "missing target framework");

        var target = Instruction.Create(OpCodes.Nop);
        Require(MetadataInspectorProgram.FormatOperand(null) == "-", "null operand");
        Require(MetadataInspectorProgram.FormatOperand(target).StartsWith("target", StringComparison.Ordinal), "instruction operand");
        Require(MetadataInspectorProgram.FormatOperand(new[] { target }).StartsWith("targets", StringComparison.Ordinal), "instruction-array operand");
        Require(MetadataInspectorProgram.FormatOperand(Array.Empty<Instruction>()).StartsWith("targets", StringComparison.Ordinal), "empty instruction-array operand");
        Require(MetadataInspectorProgram.FormatOperand("probe").StartsWith("string", StringComparison.Ordinal), "string operand");
        Require(MetadataInspectorProgram.FormatOperand(ScalarOperand).StartsWith("scalar", StringComparison.Ordinal), "scalar operand");
        Require(MetadataInspectorProgram.FormatOperand(module.TypeSystem.Int32).StartsWith("type", StringComparison.Ordinal), "type operand");
        var fieldReference = new FieldReference("field", module.TypeSystem.Byte, marker);
        Require(MetadataInspectorProgram.FormatOperand(fieldReference).StartsWith("field", StringComparison.Ordinal), "field operand");
        var methodReference = new MethodReference("method", module.TypeSystem.Void, marker);
        Require(MetadataInspectorProgram.FormatOperand(methodReference).StartsWith("method", StringComparison.Ordinal), "parameterless method operand");
        methodReference.Parameters.Add(new ParameterDefinition(module.TypeSystem.Byte));
        Require(MetadataInspectorProgram.FormatOperand(methodReference).Contains("parameters=1", StringComparison.Ordinal), "parameterized method operand");
        ExpectThrows<InvalidDataException>(static () => MetadataInspectorProgram.FormatOperand(new()));

        var plainProvider = new FieldDefinition("plain", FieldAttributes.Private, module.TypeSystem.String);
        Require(MetadataInspectorProgram.ElementNullability(module.TypeSystem.String, plainProvider) == "-", "non-array element nullability");
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.Int32, plainProvider, 0) == "NotNull", "value nullability");
        var nullableValue = new TypeReference("System", "Nullable`1", module, module.TypeSystem.CoreLibrary) { IsValueType = true };
        Require(MetadataInspectorProgram.Nullability(nullableValue, plainProvider, 0) == "Nullable", "nullable value nullability");
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.String, plainProvider, 0) == "Unknown", "oblivious nullability");
        Require(MetadataInspectorProgram.ElementNullability(new ArrayType(module.TypeSystem.Byte), plainProvider) == "NotNull", "byte element nullability");

        var singleFlags = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableAttribute", module.TypeSystem.Byte, (byte)1);
        Require(MetadataInspectorProgram.NullableFlags(singleFlags) is [1], "single nullable flag");
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.String, singleFlags, 0) == "NotNull", "single flag state");
        var flagArguments = new[]
        {
            new CustomAttributeArgument(module.TypeSystem.Byte, (byte)2),
            new CustomAttributeArgument(module.TypeSystem.Byte, (byte)1),
        };
        var arrayFlags = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableAttribute", new ArrayType(module.TypeSystem.Byte), flagArguments);
        Require(MetadataInspectorProgram.NullableFlags(arrayFlags) is [2, 1], "array nullable flags");
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.String, arrayFlags, 4) == "NotNull", "clamped nullable flag");
        var emptyFlags = ProviderWithAttribute(
            module,
            "System.Runtime.CompilerServices",
            "NullableAttribute",
            new ArrayType(module.TypeSystem.Byte),
            Array.Empty<CustomAttributeArgument>());
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.String, emptyFlags, 0) == "Unknown", "empty nullable flags");
        var malformedFlags = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableAttribute", module.TypeSystem.String, "bad");
        Require(MetadataInspectorProgram.NullableFlags(malformedFlags) is null, "malformed nullable flags");
        var noArgumentFlags = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableAttribute", null, null);
        Require(MetadataInspectorProgram.NullableFlags(noArgumentFlags) is null, "argumentless nullable flags");
        Require(MetadataInspectorProgram.NullableFlags(plainProvider) is null, "missing nullable flags");

        var providerContext = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableContextAttribute", module.TypeSystem.Byte, (byte)2);
        Require(MetadataInspectorProgram.NullableContext(providerContext) == 2, "provider nullable context");
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.String, providerContext, 0) == "Nullable", "provider context state");
        var contextOne = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableContextAttribute", module.TypeSystem.Byte, (byte)1);
        Require(MetadataInspectorProgram.Nullability(module.TypeSystem.String, plainProvider, 0, plainProvider, contextOne) == "NotNull", "outer context state");
        var malformedContext = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableContextAttribute", module.TypeSystem.String, "bad");
        Require(MetadataInspectorProgram.NullableContext(malformedContext) is null, "malformed nullable context");
        var noArgumentContext = ProviderWithAttribute(module, "System.Runtime.CompilerServices", "NullableContextAttribute", null, null);
        Require(MetadataInspectorProgram.NullableContext(noArgumentContext) is null, "argumentless nullable context");
        Require(MetadataInspectorProgram.NullableContext(plainProvider) is null, "missing nullable context");
        Require(MetadataInspectorProgram.NullableState(0) == "Unknown", "unknown nullable state");
        Require(MetadataInspectorProgram.NullableState(1) == "NotNull", "not-null state");
        Require(MetadataInspectorProgram.NullableState(2) == "Nullable", "nullable state");
        Require(MetadataInspectorProgram.NullableValues((byte)1) is [1], "direct nullable byte");
        Require(MetadataInspectorProgram.NullableValues(flagArguments) is [2, 1], "direct nullable array");
        Require(MetadataInspectorProgram.NullableValues("bad") is null, "direct malformed nullable value");
    }

    private static FieldDefinition ProviderWithAttribute(
        ModuleDefinition module,
        string attributeNamespace,
        string attributeName,
        TypeReference? argumentType,
        object? argumentValue)
    {
        var provider = new FieldDefinition($"provider{Guid.NewGuid():N}", FieldAttributes.Private, module.TypeSystem.String);
        var attributeType = new TypeReference(attributeNamespace, attributeName, module, module.TypeSystem.CoreLibrary);
        var constructor = new MethodReference(".ctor", module.TypeSystem.Void, attributeType) { HasThis = true };
        var attribute = new CustomAttribute(constructor);
        if (argumentType is not null)
        {
            attribute.ConstructorArguments.Add(new CustomAttributeArgument(argumentType, argumentValue));
        }

        provider.CustomAttributes.Add(attribute);
        return provider;
    }

    private static string CreateInspectorFixture(string temp)
    {
        var path = Path.Combine(temp, "ToolCoverageInspectorFixture.dll");
        using var assembly = AssemblyDefinition.CreateAssembly(
            new AssemblyNameDefinition("ToolCoverageInspectorFixture", new Version(1, 0)),
            "ToolCoverageInspectorFixture",
            ModuleKind.Dll);
        var module = assembly.MainModule;
        var type = new TypeDefinition(
            "System.Windows.Media.Imaging",
            "BitmapMetadataBlob",
            TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit,
            module.TypeSystem.Object);
        module.Types.Add(type);

        var arrayType = new ArrayType(module.TypeSystem.Byte);
        type.Fields.Add(new FieldDefinition("_blob", FieldAttributes.Private, arrayType));
        var constructor = new MethodDefinition(
            ".ctor",
            MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
            module.TypeSystem.Void);
        constructor.Parameters.Add(new ParameterDefinition("blob", ParameterAttributes.None, arrayType));
        var objectConstructor = new MethodReference(".ctor", module.TypeSystem.Void, module.TypeSystem.Object) { HasThis = true };
        constructor.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        constructor.Body.Instructions.Add(Instruction.Create(OpCodes.Call, objectConstructor));
        constructor.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        type.Methods.Add(constructor);

        var getter = new MethodDefinition("GetBlobValue", MethodAttributes.Public | MethodAttributes.HideBySig, arrayType);
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ldnull));
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        type.Methods.Add(getter);
        type.Methods.Add(new MethodDefinition(
            "AbstractProbe",
            MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot,
            arrayType));
        assembly.Write(path);
        return path;
    }

    private static void RunMalformedBranch(string temp, string? conditionCoverage, string label)
    {
        var input = Path.Combine(temp, $"malformed-branch-{label}.xml");
        var attribute = conditionCoverage is null ? string.Empty : $" condition-coverage=\"{conditionCoverage}\"";
        File.WriteAllText(
            input,
            $"<coverage><class filename=\"selected.cs\"><lines><line number=\"1\" hits=\"1\" branch=\"true\"{attribute} /></lines></class></coverage>");
        ExpectThrows<InvalidDataException>(
            () => CoverageMutatorProgram.Main([input, Path.Combine(temp, $"malformed-branch-{label}-output.xml"), "selected.cs", ZeroHits]));
    }

    private static void Require(bool condition, string description)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException($"Scenario failed: {description}");
    }

    private static void ExpectThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).FullName}.");
    }
}

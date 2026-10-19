// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Xml.Linq;
using Mono.Cecil;
using XamlSourceInfoParityV3899.Coverage;
using XamlSourceInfoParityV3899.Metadata;
using XamlSourceInfoParityV3899.Negatives;

namespace XamlSourceInfoParityV3899.ToolSelfTests;

/// <summary>Exercises the retained tool entry points through their real file contracts.</summary>
public sealed class ToolTests
{
    /// <summary>The exit code used for invalid tool invocations.</summary>
    private const int InvalidArgumentsExitCode = 2;

    /// <summary>The numeric operand used to exercise invariant formatting.</summary>
    private const int NumericOperand = 7;

    /// <summary>The selected synthetic Cobertura source name.</summary>
    private const string SelectedFilename = "selected.cs";

    /// <summary>The hit-loss mutation mode.</summary>
    private const string ZeroHitsMode = "zero-hits";

    /// <summary>The complete named source-mutation inventory.</summary>
    private static readonly string[] Mutations =
    [
        "sealed-type",
        "renamed-parameter",
        "nullable-uri",
        "reject-null",
        "clamp-integers",
        "swapped-integers",
        "explicit-uri-storage",
        "missing-private-setter",
        "readonly-explicit-field",
        "remove-debugger-display",
        "changed-debugger-display",
        "extra-public-member",
        "emitted-suppression",
    ];

    /// <summary>The authority profiles and environment variables used by the inspector.</summary>
    private static readonly (string Profile, string Variable)[] Profiles =
    [
        ("ref", "XAML_SOURCE_INFO_REF"),
        ("runtime", "XAML_SOURCE_INFO_RUNTIME"),
        ("candidate", "XAML_SOURCE_INFO_CANDIDATE"),
    ];

    /// <summary>Coverage controls update complete-file line and branch totals coherently.</summary>
    [Test]
    public void CoverageMutatorProducesBothNegativeProfiles()
    {
        using var fixture = new Fixture();
        var positive = fixture.NewPath("positive.xml");
        File.WriteAllText(
            positive,
            """
            <coverage lines-covered="2" lines-valid="3" branches-covered="1" branches-valid="2">
              <packages><package line-rate="0.66" branch-rate="0.5"><classes>
                <class name="Selected" filename="selected.cs" line-rate="1" branch-rate="0.5">
                  <methods><method name="M" line-rate="1" branch-rate="0.5"><lines>
                    <line number="1" hits="1" branch="true" condition-coverage="50% (1/2)">
                      <conditions><condition number="0" coverage="50%" /></conditions>
                    </line>
                  </lines></method><method name="NoLines" /></methods>
                  <lines>
                    <line number="1" hits="1" branch="true" condition-coverage="50% (1/2)">
                      <conditions><condition number="0" coverage="50%" /></conditions>
                    </line>
                    <line number="2" hits="1" />
                  </lines>
                </class>
                <class name="Other" filename="other.cs"><lines><line number="1" hits="1" /></lines></class>
              </classes></package><package /></packages>
            </coverage>
            """);

        var zero = fixture.NewPath("zero.xml");
        Require(CoverageMutatorProgram.Main([positive, zero, SelectedFilename, ZeroHitsMode]) == 0, "zero-hits failed");
        var zeroDocument = XDocument.Load(zero);
        Require((string?)zeroDocument.Root?.Attribute("lines-covered") == "1", "zero line total was not coherent");
        Require((string?)zeroDocument.Root?.Attribute("branches-covered") == "0", "zero branch total was not coherent");

        var removed = fixture.NewPath("removed.xml");
        Require(
            CoverageMutatorProgram.Main([positive, removed, SelectedFilename, "remove-file"]) == 0,
            "remove-file failed");
        Require(!HasClass(XDocument.Load(removed), SelectedFilename), "selected file survived removal");
        ExerciseInvalidCoverageInputs(fixture, positive);
    }

    /// <summary>Every declared source mutation is distinct and the CLI fails closed.</summary>
    [Test]
    public void EverySourceMutationIsCreatedExactlyOnce()
    {
        using var fixture = new Fixture();
        var source = RequiredEnvironment("XAML_SOURCE_INFO_SOURCE");
        foreach (var mutation in Mutations)
        {
            var output = fixture.NewPath($"{mutation}.cs");
            Require(NegativeControlsProgram.Main([source, output, mutation]) == 0, $"{mutation} failed");
            Require(
                File.Exists(output) && File.ReadAllText(output) != File.ReadAllText(source),
                $"{mutation} did not alter the source");
        }

        Require(
            NegativeControlsProgram.Main([]) == InvalidArgumentsExitCode,
            "missing mutation arguments were accepted");
        Require(
            NegativeControlsProgram.Main([source, fixture.NewPath("unknown.cs"), "unknown"])
                == InvalidArgumentsExitCode,
            "unknown mutation was accepted");
        var missingAnchor = fixture.NewPath("missing-anchor.cs");
        File.WriteAllText(missingAnchor, "public class Other { }");
        RequireThrows(() => NegativeControlsProgram.Main([missingAnchor, fixture.NewPath("missing-anchor-output.cs"), "sealed-type"]), "missing anchor was accepted");
        var duplicateAnchor = fixture.NewPath("duplicate-anchor.cs");
        File.WriteAllText(duplicateAnchor, File.ReadAllText(source) + File.ReadAllText(source));
        RequireThrows(() => NegativeControlsProgram.Main([duplicateAnchor, fixture.NewPath("duplicate-anchor-output.cs"), "sealed-type"]), "duplicate anchor was accepted");
    }

    /// <summary>The inspector emits complete distinct raw REF, runtime, and candidate profiles.</summary>
    [Test]
    public void MetadataInspectorReadsEveryAuthorityProfileWithoutLoading()
    {
        using var fixture = new Fixture();
        foreach (var (profile, variable) in Profiles)
        {
            var receipt = fixture.NewPath($"{profile}.txt");
            Require(
                MetadataInspectorProgram.Main([profile, RequiredEnvironment(variable), receipt]) == 0,
                $"{profile} inspection failed");
            var text = File.ReadAllText(receipt);
            Require(
                text.Contains("TYPE System.Windows.Diagnostics.XamlSourceInfo", StringComparison.Ordinal),
                $"{profile} missed the selected type");
            Require(
                text.Contains("BOUNDARY metadata-only", StringComparison.Ordinal),
                $"{profile} missed the no-load boundary");
        }

        Require(
            MetadataInspectorProgram.Main([]) == InvalidArgumentsExitCode,
            "missing inspector arguments were accepted");
        RequireThrows(
            () => MetadataInspectorProgram.Main(["missing-type", typeof(MetadataInspectorProgram).Assembly.Location, fixture.NewPath("missing-type.txt")]),
            "an actor without XamlSourceInfo was accepted");
        var synthetic = fixture.NewPath("synthetic.dll");
        CreateBodylessActor(synthetic);
        var syntheticReceipt = fixture.NewPath("synthetic.txt");
        Require(MetadataInspectorProgram.Main(["synthetic", synthetic, syntheticReceipt]) == 0, "bodyless actor inspection failed");
        Require(File.ReadAllText(syntheticReceipt).Contains("BODY -", StringComparison.Ordinal), "bodyless method was not recorded");
        Require(
            MetadataInspectorProgram.FormatOperandForSelfTest(NumericOperand)
                == NumericOperand.ToString(CultureInfo.InvariantCulture),
            "numeric operand formatting changed");
        RequireThrows(
            static () => MetadataInspectorProgram.FormatOperandForSelfTest(new()),
            "unsupported operand was accepted");
    }

    /// <summary>Exercises invalid coverage-mutator inputs.</summary>
    /// <param name="fixture">The temporary fixture.</param>
    /// <param name="positive">The positive report path.</param>
    private static void ExerciseInvalidCoverageInputs(Fixture fixture, string positive)
    {
        Require(CoverageMutatorProgram.Main([]) == InvalidArgumentsExitCode, "missing arguments were accepted");
        Require(
            CoverageMutatorProgram.Main([positive, fixture.NewPath("bad.xml"), SelectedFilename, "bad-mode"])
                == InvalidArgumentsExitCode,
            "bad mode was accepted");
        RequireThrows(
            () => CoverageMutatorProgram.Main(
                [positive, fixture.NewPath("missing.xml"), "missing.cs", ZeroHitsMode]),
            "missing file was accepted");

        var noLines = fixture.NewPath("no-lines.xml");
        File.WriteAllText(
            noLines,
            """
            <coverage><packages><package><classes>
              <class name="Empty" filename="empty.cs"><lines /></class>
            </classes></package></packages></coverage>
            """);
        RequireThrows(
            () => CoverageMutatorProgram.Main(
                [noLines, fixture.NewPath("empty.xml"), "empty.cs", ZeroHitsMode]),
            "empty file was accepted");

        var invalidBranch = fixture.NewPath("invalid-branch.xml");
        File.WriteAllText(
            invalidBranch,
            """
            <coverage><packages><package><classes><class name="Bad" filename="bad.cs"><lines>
              <line number="1" hits="1" branch="true" condition-coverage="bad" />
            </lines></class></classes></package></packages></coverage>
            """);
        RequireThrows(
            () => CoverageMutatorProgram.Main(
                [invalidBranch, fixture.NewPath("invalid-output.xml"), "bad.cs", ZeroHitsMode]),
            "invalid branch counts were accepted");
        var missingBranchCounts = fixture.NewPath("missing-branch-counts.xml");
        File.WriteAllText(
            missingBranchCounts,
            """
            <coverage><packages><package><classes><class name="Bad" filename="bad.cs"><lines>
              <line number="1" hits="1" branch="true" />
            </lines></class></classes></package></packages></coverage>
            """);
        RequireThrows(
            () => CoverageMutatorProgram.Main(
                [missingBranchCounts, fixture.NewPath("missing-branch-output.xml"), "bad.cs", ZeroHitsMode]),
            "missing branch counts were accepted");
    }

    /// <summary>Checks for a class with an exact source filename.</summary>
    /// <param name="document">The Cobertura document.</param>
    /// <param name="filename">The exact source filename.</param>
    /// <returns>True when a matching class exists.</returns>
    private static bool HasClass(XDocument document, string filename)
    {
        foreach (var element in document.Descendants("class"))
        {
            if (string.Equals((string?)element.Attribute(nameof(filename)), filename, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns an existing path from the named environment variable.</summary>
    /// <param name="name">The environment variable name.</param>
    /// <returns>The validated path.</returns>
    private static string RequiredEnvironment(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return !string.IsNullOrWhiteSpace(value) && File.Exists(value)
            ? value
            : throw new InvalidOperationException($"{name} must name an existing file.");
    }

    /// <summary>Requires a test condition.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="message">The failure message.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Requires an action to throw <see cref="InvalidOperationException"/>.</summary>
    /// <param name="action">The action.</param>
    /// <param name="message">The failure message.</param>
    private static void RequireThrows(Action action, string message)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Creates a synthetic actor containing a bodyless selected type.</summary>
    /// <param name="path">The destination assembly path.</param>
    private static void CreateBodylessActor(string path)
    {
        using var assembly = AssemblyDefinition.CreateAssembly(
            new("Synthetic", new Version(1, 0, 0, 0)),
            "Synthetic",
            ModuleKind.Dll);
        assembly.Name.PublicKey = null;
        assembly.Name.PublicKeyToken = null;
        TypeDefinition type = new(
            "System.Windows.Diagnostics",
            "XamlSourceInfo",
            TypeAttributes.Public | TypeAttributes.Abstract,
            assembly.MainModule.TypeSystem.Object);
        type.Interfaces.Add(new(assembly.MainModule.ImportReference(typeof(IDisposable))));
        type.Methods.Add(new(
            "NoBody",
            MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual,
            assembly.MainModule.TypeSystem.Void));
        AddNamedAttribute(type, assembly.MainModule);
        AddOneSidedProperties(type, assembly.MainModule.TypeSystem.Int32);
        assembly.MainModule.Types.Add(type);
        assembly.Write(path);
    }

    /// <summary>Adds one synthetic named custom attribute argument.</summary>
    /// <param name="type">The selected synthetic type.</param>
    /// <param name="module">The synthetic module.</param>
    private static void AddNamedAttribute(TypeDefinition type, ModuleDefinition module)
    {
        var constructor = typeof(ObsoleteAttribute).GetConstructor([typeof(string)])
            ?? throw new InvalidOperationException("ObsoleteAttribute string constructor is unavailable.");
        CustomAttribute attribute = new(module.ImportReference(constructor));
        attribute.ConstructorArguments.Add(new(module.TypeSystem.String, "synthetic"));
        attribute.Properties.Add(new(
            "DiagnosticId",
            new CustomAttributeArgument(module.TypeSystem.String, "SYNTHETIC")));
        type.CustomAttributes.Add(attribute);
    }

    /// <summary>Adds getter-only and setter-only synthetic properties.</summary>
    /// <param name="type">The selected synthetic type.</param>
    /// <param name="propertyType">The property type.</param>
    private static void AddOneSidedProperties(TypeDefinition type, TypeReference propertyType)
    {
        MethodDefinition getter = new(
            "get_GetOnly",
            MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual |
                MethodAttributes.SpecialName,
            propertyType);
        type.Methods.Add(getter);
        PropertyDefinition getOnly = new("GetOnly", PropertyAttributes.None, propertyType)
        {
            GetMethod = getter,
        };
        type.Properties.Add(getOnly);

        MethodDefinition setter = new(
            "set_SetOnly",
            MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual |
                MethodAttributes.SpecialName,
            propertyType.Module.TypeSystem.Void);
        setter.Parameters.Add(new("value", ParameterAttributes.None, propertyType));
        type.Methods.Add(setter);
        PropertyDefinition setOnly = new("SetOnly", PropertyAttributes.None, propertyType)
        {
            SetMethod = setter,
        };
        type.Properties.Add(setOnly);
    }

    /// <summary>Owns one temporary self-test directory.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The owned temporary directory.</summary>
        private readonly string _directory = Path.Combine(
            Path.GetTempPath(),
            $"xaml-source-info-tools-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture() => Directory.CreateDirectory(_directory);

        /// <summary>Creates a path within the owned directory.</summary>
        /// <param name="name">The leaf filename.</param>
        /// <returns>The absolute path.</returns>
        public string NewPath(string name) => Path.Combine(_directory, name);

        /// <summary>Deletes the owned directory.</summary>
        public void Dispose() => Directory.Delete(_directory, recursive: true);
    }
}

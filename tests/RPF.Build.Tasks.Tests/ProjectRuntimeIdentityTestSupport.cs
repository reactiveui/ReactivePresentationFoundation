// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Repeated literals below are deps.json protocol keys and deliberately synthetic graph data.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json.Nodes;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using RPF.System.Xaml.Build;

namespace RPF.Build.Tasks.Tests;

/// <summary>Owns synthetic dependency documents and actual product reference paths.</summary>
[SuppressMessage("Maintainability", "SST1486", Justification = "Explicit protocol keys and synthetic graph vectors keep the tested dependency shapes readable.")]
internal sealed class ProjectRuntimeIdentityTestSupport : IDisposable
{
    /// <summary>The synthetic project library key.</summary>
    internal const string ProjectKey = "RPF.WindowsBase.Facade/1.0.0";

    /// <summary>The first synthetic deps target key.</summary>
    internal const string TargetKey = ".NETCoreApp,Version=v10.0";

    /// <summary>The actual candidate facade's physical filename.</summary>
    internal const string RuntimeFile = "WindowsBase.dll";

    /// <summary>The ECMA-335 custom attribute blob prolog.</summary>
    private const ushort CustomAttributeProlog = 1;

    /// <summary>The number of assembly/file version components.</summary>
    private const int VersionComponents = 4;

    /// <summary>Initializes a new instance of the <see cref="ProjectRuntimeIdentityTestSupport"/> class with a unique filesystem workspace.</summary>
    internal ProjectRuntimeIdentityTestSupport()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), $"rpf-runtime-identity-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(DirectoryPath);
        DependencyFile = Path.Combine(DirectoryPath, "consumer.deps.json");
    }

    /// <summary>Gets the private test directory.</summary>
    internal string DirectoryPath { get; }

    /// <summary>Gets the dependency document path.</summary>
    internal string DependencyFile { get; }

    /// <summary>Deletes this test's files.</summary>
    public void Dispose() => Directory.Delete(DirectoryPath, recursive: true);

    /// <summary>Finds an actual project output, without loading or synthesizing its metadata.</summary>
    /// <param name="name">The physical output filename.</param>
    /// <returns>The existing actual reference path.</returns>
    internal static string ReferencePath(string name)
    {
        var directory = AppContext.BaseDirectory;
        foreach (var attribute in typeof(ProjectRuntimeIdentityTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (attribute.Key == "RuntimeIdentityReferenceDirectory" && !string.IsNullOrEmpty(attribute.Value))
            {
                directory = attribute.Value;
            }
        }

        var path = Path.Combine(directory, name);
        Check(File.Exists(path), $"Actual project reference output is missing: {path}");
        return path;
    }

    /// <summary>Reads independent expected versions from the actual managed PE's assembly metadata.</summary>
    /// <param name="path">The actual reference DLL.</param>
    /// <returns>The assembly and file versions carried by that DLL.</returns>
    internal static (string Assembly, string File) Versions(string path)
    {
        using var stream = File.OpenRead(path);
        using PEReader pe = new(stream);
        var metadata = pe.GetMetadataReader();
        var definition = metadata.GetAssemblyDefinition();
        var assemblyVersion = definition.Version.ToString(VersionComponents);
        foreach (var handle in definition.GetCustomAttributes())
        {
            var attribute = metadata.GetCustomAttribute(handle);
            if (!IsFileVersion(metadata, attribute))
            {
                continue;
            }

            var blob = metadata.GetBlobReader(attribute.Value);
            Check(blob.ReadUInt16() == CustomAttributeProlog, "Invalid actual AssemblyFileVersionAttribute prolog.");
            var fileVersion = Version.Parse(blob.ReadSerializedString()!).ToString(VersionComponents);
            return (assemblyVersion, fileVersion);
        }

        throw new InvalidDataException($"The actual reference DLL has no AssemblyFileVersionAttribute: {path}");
    }

    /// <summary>Creates synthetic deps data; no actual assembly metadata is invented here.</summary>
    /// <returns>A synthetic graph containing project, package, resource, native and unmatched assets.</returns>
    internal static JsonObject Document()
    {
        return JsonNode.Parse("""
            {
              "runtimeTarget":{"name":".NETCoreApp,Version=v10.0","signature":"retain-signature"},
              "compilationOptions":{"defines":["RETAIN"]},
              "targets":{
                ".NETCoreApp,Version=v10.0":{
                  "Consumer/1.0.0":{"dependencies":{"RPF.WindowsBase.Facade":"1.0.0","Example.Package":"2.0.0"}},
                  "RPF.WindowsBase.Facade/1.0.0":{
                    "dependencies":{"Example.Package":"2.0.0"},
                    "runtime":{
                      "WindowsBase.dll":{"assemblyVersion":"0.0.0.0","fileVersion":"0.0.0.0","retain":"project"},
                      "Unmatched.dll":{"assemblyVersion":"8.7.6.5","fileVersion":"8.7.6.5"},
                      "native.so":{"retain":"non-managed"}
                    },
                    "resources":{"fr/WindowsBase.resources.dll":{"locale":"fr"}},
                    "native":{"runtimes/linux-x64/native/retain.so":{}},
                    "runtimeTargets":{"runtimes/win-x64/WindowsBase.dll":{"rid":"win-x64","assetType":"runtime","retain":true}}
                  },
                  "Example.Package/2.0.0":{"runtime":{"WindowsBase.dll":{"assemblyVersion":"7.6.5.4","fileVersion":"7.6.5.4"}}}
                }
              },
              "libraries":{
                "Consumer/1.0.0":{"type":"project","serviceable":false,"sha512":""},
                "RPF.WindowsBase.Facade/1.0.0":{"type":"project","serviceable":false,"sha512":"","path":"../renamed.csproj"},
                "Example.Package/2.0.0":{"type":"package","serviceable":true,"sha512":"retain-hash"}
              }
            }
            """)!.AsObject();
    }

    /// <summary>Finds the synthetic project's normal runtime entry.</summary>
    /// <param name="document">The deps document.</param>
    /// <returns>The existing WindowsBase runtime metadata object.</returns>
    internal static JsonObject Asset(JsonObject document) => document["targets"]![TargetKey]![ProjectKey]!["runtime"]![RuntimeFile]!.AsObject();

    /// <summary>Sets expected version fields using independent real PE metadata.</summary>
    /// <param name="asset">The expected existing runtime entry.</param>
    /// <param name="path">The actual output path.</param>
    internal static void SetExpected(JsonObject asset, string path)
    {
        var versions = Versions(path);
        asset["assemblyVersion"] = versions.Assembly;
        asset["fileVersion"] = versions.File;
    }

    /// <summary>Creates an MSBuild task whose only fake dependency is its logging engine.</summary>
    /// <param name="dependencyFile">The real deps path.</param>
    /// <param name="references">The real physical reference paths.</param>
    /// <returns>The actual task and its captured logging.</returns>
    internal static (RepairProjectRuntimeIdentity Task, RecordingBuildEngine Engine) CreateTask(string dependencyFile, params string[] references)
    {
        var engine = new RecordingBuildEngine();
        var items = new ITaskItem[references.Length];
        for (var index = 0; index < references.Length; index++)
        {
            items[index] = new TaskItem(references[index]);
        }

        RepairProjectRuntimeIdentity task = new() { BuildEngine = engine, DependencyFile = dependencyFile, References = items };
        return (task, engine);
    }

    /// <summary>Raises a readable assertion failure when a contract is violated.</summary>
    /// <param name="condition">The expected condition.</param>
    /// <param name="message">The failure description.</param>
    internal static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Writes the synthetic deps input.</summary>
    /// <param name="document">The synthetic input document.</param>
    internal void Write(JsonObject document) => File.WriteAllText(DependencyFile, document.ToJsonString());

    /// <summary>Creates a clearly synthetic invalid-input assembly with no file version, never used as product evidence.</summary>
    /// <returns>The deliberately versionless managed PE input path.</returns>
    internal string CreateSyntheticVersionlessInvalidInput()
    {
        const string SyntheticName = "SyntheticVersionlessValidationOnly";
        MetadataBuilder metadata = new();
        _ = metadata.AddModule(0, metadata.GetOrAddString($"{SyntheticName}.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        _ = metadata.AddAssembly(metadata.GetOrAddString(SyntheticName), new(0, 0, 0, 0), default, default, default, default);
        _ = metadata.AddTypeDefinition(
            TypeAttributes.NotPublic,
            default,
            metadata.GetOrAddString("<Module>"),
            default,
            MetadataTokens.FieldDefinitionHandle(1),
            MetadataTokens.MethodDefinitionHandle(1));
        PEHeaderBuilder header = new(imageCharacteristics: Characteristics.ExecutableImage | Characteristics.Dll);
        ManagedPEBuilder builder = new(header, new MetadataRootBuilder(metadata), new BlobBuilder());
        BlobBuilder content = new();
        _ = builder.Serialize(content);
        var path = Path.Combine(DirectoryPath, $"{SyntheticName}.dll");
        using var output = File.Create(path);
        content.WriteContentTo(output);
        return path;
    }

    /// <summary>Asserts a successful actual task invocation and its complete semantic output.</summary>
    /// <param name="expected">The expected dependency graph.</param>
    /// <param name="references">The actual resolved outputs.</param>
    internal void ExpectSuccess(JsonObject expected, params string[] references)
    {
        var invocation = CreateTask(DependencyFile, references);
        Check(invocation.Task.Execute(), $"Repair task failed: {invocation.Engine.FirstError}");
        Check(invocation.Engine.Errors.Count == 0, "A successful repair logged an error.");
        Check(JsonNode.DeepEquals(expected, JsonNode.Parse(File.ReadAllText(DependencyFile))), "Repair changed data outside the expected version fields.");
        Check(Directory.GetFiles(DirectoryPath).Length == 1, "Repair left a temporary file behind.");
    }

    /// <summary>Asserts failure, diagnostic quality and byte preservation.</summary>
    /// <param name="references">The actual or deliberately invalid reference paths.</param>
    /// <returns>The task's captured error text.</returns>
    internal string ExpectFailure(params string[] references)
    {
        var before = File.ReadAllBytes(DependencyFile);
        var invocation = CreateTask(DependencyFile, references);
        Check(!invocation.Task.Execute(), "An invalid input unexpectedly succeeded.");
        Check(invocation.Engine.Errors.Count == 1, "Failure must log exactly one MSBuild error.");
        Check(invocation.Engine.Errors[0].Code == "RPF0012", "Failure did not use RPF0012.");
        Check(!string.IsNullOrWhiteSpace(invocation.Engine.FirstError), "Failure logged an empty diagnostic.");
        Check(before.AsSpan().SequenceEqual(File.ReadAllBytes(DependencyFile)), "Failure partially rewrote the dependency document.");
        return invocation.Engine.FirstError;
    }

    /// <summary>Identifies the BCL AssemblyFileVersionAttribute constructor in real metadata.</summary>
    /// <param name="metadata">The actual PE metadata.</param>
    /// <param name="attribute">An assembly custom attribute.</param>
    /// <returns>Whether the attribute carries the file version.</returns>
    private static bool IsFileVersion(MetadataReader metadata, CustomAttribute attribute)
    {
        if (attribute.Constructor.Kind != HandleKind.MemberReference)
        {
            return false;
        }

        var constructor = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
        if (constructor.Parent.Kind != HandleKind.TypeReference)
        {
            return false;
        }

        var type = metadata.GetTypeReference((TypeReferenceHandle)constructor.Parent);
        return metadata.StringComparer.Equals(type.Namespace, "System.Reflection")
            && metadata.StringComparer.Equals(type.Name, nameof(AssemblyFileVersionAttribute));
    }

    /// <summary>Captures the public MSBuild logging contract without mocking any identity or IO operation.</summary>
    internal sealed class RecordingBuildEngine : IBuildEngine
    {
        /// <inheritdoc />
        public bool ContinueOnError => false;

        /// <inheritdoc />
        public int LineNumberOfTaskNode => 0;

        /// <inheritdoc />
        public int ColumnNumberOfTaskNode => 0;

        /// <inheritdoc />
        public string ProjectFileOfTaskNode => "SyntheticRuntimeIdentityTests.proj";

        /// <summary>Gets captured build errors.</summary>
        internal List<BuildErrorEventArgs> Errors { get; } = [];

        /// <summary>Gets the first diagnostic text.</summary>
        internal string FirstError => Errors.Count == 0 ? string.Empty : Errors[0].Message ?? string.Empty;

        /// <inheritdoc />
        public void LogErrorEvent(BuildErrorEventArgs e) => Errors.Add(e);

        /// <inheritdoc />
        public void LogWarningEvent(BuildWarningEventArgs e) => _ = e;

        /// <inheritdoc />
        public void LogMessageEvent(BuildMessageEventArgs e) => _ = e;

        /// <inheritdoc />
        public void LogCustomEvent(CustomBuildEventArgs e) => _ = e;

        /// <inheritdoc />
        public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties, IDictionary targetOutputs)
            => throw new InvalidOperationException("The identity repair task must not build another project.");
    }
}

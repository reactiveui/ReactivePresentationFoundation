// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// These are synthetic deps.json vectors. Every successful identity comes from a real built project DLL.
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using RPF.System.Xaml.Build;
using static RPF.Build.Tasks.Tests.ProjectRuntimeIdentityTestSupport;

namespace RPF.Build.Tasks.Tests;

/// <summary>Exercises the actual MSBuild task against real output metadata and synthetic dependency graphs.</summary>
[SuppressMessage("Maintainability", "SST1486", Justification = "Explicit protocol keys and synthetic graph vectors keep the tested dependency shapes readable.")]
public sealed class ProjectRuntimeIdentityTests
{
    /// <summary>The deps assembly version property.</summary>
    private const string AssemblyVersionKey = "assemblyVersion";

    /// <summary>The deps file version property.</summary>
    private const string FileVersionKey = "fileVersion";

    /// <summary>The second actual candidate reference output filename.</summary>
    private const string PresentationCoreFile = "PresentationCore.dll";

    /// <summary>A second synthetic TFM and RID target key.</summary>
    private const string AdditionalTarget = ".NETCoreApp,Version=v11.0/linux-x64";

    /// <summary>A valid filename whose temporary sibling exceeds the usual component length limit.</summary>
    private const int LongFilenameLength = 240;

    /// <summary>Repairs all matching project entries across target graphs while retaining everything else.</summary>
    [Test]
    public void RepairsOnlyExistingProjectRuntimeVersionFieldsAcrossTargets()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        var target = document["targets"]![TargetKey]!.AsObject();
        target["RPF.PresentationCore/1.0.0"] = JsonNode.Parse("""
            {"runtime":{"lib/net10.0/PresentationCore.dll":{"retain":"nested"}}}
            """);
        document["libraries"]!["RPF.PresentationCore/1.0.0"] = JsonNode.Parse("""{"type":"project","path":"renamed-project.csproj"}""");
        document["targets"]![AdditionalTarget] = target.DeepClone();
        files.Write(document);
        var expected = document.DeepClone().AsObject();
        foreach (var pair in expected["targets"]!.AsObject())
        {
            SetExpected(pair.Value![ProjectKey]!["runtime"]![RuntimeFile]!.AsObject(), ReferencePath(RuntimeFile));
            SetExpected(pair.Value!["RPF.PresentationCore/1.0.0"]!["runtime"]!["lib/net10.0/PresentationCore.dll"]!.AsObject(), ReferencePath(PresentationCoreFile));
        }

        files.ExpectSuccess(expected, ReferencePath(RuntimeFile), ReferencePath(PresentationCoreFile));
    }

    /// <summary>Repairs an absent, malformed, or independently stale version field.</summary>
    /// <param name="shape">The deliberately synthetic version-field shape.</param>
    [Test]
    [Arguments("missing")]
    [Arguments("null")]
    [Arguments("number")]
    [Arguments("object")]
    [Arguments("assembly-only")]
    [Arguments("file-only")]
    public void RepairsIndependentVersionFieldShapes(string shape)
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        var asset = Asset(document);
        SetExpected(asset, ReferencePath(RuntimeFile));
        ApplyVersionShape(asset, shape);
        files.Write(document);
        var expected = document.DeepClone().AsObject();
        SetExpected(Asset(expected), ReferencePath(RuntimeFile));
        files.ExpectSuccess(expected, ReferencePath(RuntimeFile));
    }

    /// <summary>Preserves exact bytes and timestamps when correct identity metadata needs no repair.</summary>
    [Test]
    public void CorrectVersionsAndRepeatedRepairDoNotWrite()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        files.Write(document);
        var expected = document.DeepClone().AsObject();
        SetExpected(Asset(expected), ReferencePath(RuntimeFile));
        files.ExpectSuccess(expected, ReferencePath(RuntimeFile));
        var original = $" \r\n{File.ReadAllText(files.DependencyFile)}\r\n  ";
        File.WriteAllText(files.DependencyFile, original);
        var timestamp = DateTime.UnixEpoch.AddDays(1);
        File.SetLastWriteTimeUtc(files.DependencyFile, timestamp);
        files.ExpectSuccess(expected, ReferencePath(RuntimeFile));
        Check(File.ReadAllText(files.DependencyFile) == original, "A no-op repair reformatted the document.");
        Check(File.GetLastWriteTimeUtc(files.DependencyFile) == timestamp, "A no-op repair rewrote the file.");
    }

    /// <summary>Accepts duplicate physical paths and distinct copies that contain identical bytes.</summary>
    [Test]
    public void DeduplicatesPhysicalReferencesAndAcceptsByteIdenticalCopies()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var original = ReferencePath(RuntimeFile);
        var copyDirectory = Path.Combine(files.DirectoryPath, "references");
        _ = Directory.CreateDirectory(copyDirectory);
        var copy = Path.Combine(copyDirectory, RuntimeFile.ToUpperInvariant());
        File.Copy(original, copy);
        var document = Document();
        files.Write(document);
        var expected = document.DeepClone().AsObject();
        SetExpected(Asset(expected), original);
        var invocation = CreateTask(files.DependencyFile, original, original, Path.Combine(Path.GetDirectoryName(original)!, ".", RuntimeFile), copy);
        Check(invocation.Task.Execute(), "Identical reference copies or normalized duplicate paths were rejected.");
        Check(invocation.Engine.Errors.Count == 0, "Valid duplicate references logged an error.");
        Check(JsonNode.DeepEquals(expected, JsonNode.Parse(File.ReadAllText(files.DependencyFile))), "Duplicate references produced an incorrect dependency graph.");
        Check(Directory.GetFiles(files.DirectoryPath).Length == 1, "Duplicate-reference repair left a temporary file.");
    }

    /// <summary>Rejects ambiguous same-filename references before writing any dependency data.</summary>
    [Test]
    public void ConflictingActualReferenceBytesFailWithoutPartialWrite()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var different = Path.Combine(files.DirectoryPath, RuntimeFile);
        File.Copy(ReferencePath(PresentationCoreFile), different);
        files.Write(Document());
        _ = files.ExpectFailure(ReferencePath(RuntimeFile), different);
    }

    /// <summary>Retains nonproject, unmatched, incomplete and nonobject unrelated graph data byte for byte.</summary>
    [Test]
    public void UnmatchedAndNonprojectGraphsDoNotWrite()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        document["libraries"]![ProjectKey]!["type"] = "package";
        AddIgnoredGraphShapes(document);
        files.Write(document);
        var before = File.ReadAllText(files.DependencyFile);
        files.ExpectSuccess(document, ReferencePath(RuntimeFile));
        Check(File.ReadAllText(files.DependencyFile) == before, "An unrelated graph was serialized unnecessarily.");
    }

    /// <summary>Accepts empty/default references while retaining all existing dependency data.</summary>
    [Test]
    public void DefaultAndEmptyReferencesAreNoOps()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        files.Write(document);
        files.ExpectSuccess(document);
        RepairProjectRuntimeIdentity task = new() { DependencyFile = files.DependencyFile, BuildEngine = new RecordingBuildEngine() };
        Check(task.References.Length == 0, "Default references must be empty.");
        Check(task.Execute(), "Default reference invocation failed.");
    }

    /// <summary>Handles path separators and DLL filename casing as normal runtime asset names.</summary>
    /// <param name="assetName">The existing synthetic runtime asset path.</param>
    [Test]
    [Arguments("LIB\\NET10.0\\WINDOWSBASE.DLL")]
    [Arguments("lib/net10.0/windowsbase.dll")]
    public void MatchesExistingRuntimeAssetBasename(string assetName)
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        var runtimeAssets = document["targets"]![TargetKey]![ProjectKey]!["runtime"]!.AsObject();
        var metadata = Asset(document).DeepClone();
        _ = runtimeAssets.Remove(RuntimeFile);
        runtimeAssets[assetName] = metadata;
        files.Write(document);
        var expected = document.DeepClone().AsObject();
        SetExpected(expected["targets"]![TargetKey]![ProjectKey]!["runtime"]![assetName]!.AsObject(), ReferencePath(RuntimeFile));
        files.ExpectSuccess(expected, ReferencePath(RuntimeFile));
    }

    /// <summary>Reports invalid JSON and document schema through MSBuild without rewriting it.</summary>
    /// <param name="content">The deliberately invalid synthetic document.</param>
    [Test]
    [Arguments("{")]
    [Arguments("null")]
    [Arguments("[]")]
    [Arguments("{}")]
    [Arguments("{\"libraries\":[],\"targets\":{}}")]
    [Arguments("{\"libraries\":{},\"targets\":[]}")]
    [Arguments("{\"libraries\":{},\"targets\":null}")]
    public void InvalidDependencyDocumentsFailWithoutWrite(string content)
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        File.WriteAllText(files.DependencyFile, content);
        _ = files.ExpectFailure(ReferencePath(RuntimeFile));
    }

    /// <summary>Rejects bad paths and invalid PE inputs even after validating an earlier real DLL.</summary>
    /// <param name="kind">The invalid physical reference kind.</param>
    [Test]
    [Arguments("missing")]
    [Arguments("text")]
    [Arguments("directory")]
    public void InvalidPhysicalReferencesFailWithoutPartialWrite(string kind)
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        files.Write(Document());
        var invalid = Path.Combine(files.DirectoryPath, "invalid.dll");
        if (kind == "text")
        {
            File.WriteAllText(invalid, "Deliberately invalid PE input; no fake product metadata.");
        }
        else if (kind == "directory")
        {
            _ = Directory.CreateDirectory(invalid);
        }

        _ = files.ExpectFailure(ReferencePath(RuntimeFile), invalid);
    }

    /// <summary>Rejects a deliberately synthetic managed assembly without a file version before writing anything.</summary>
    [Test]
    public void SyntheticVersionlessInvalidInputFailsWithoutPartialWrite()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        files.Write(Document());
        var invalidInput = files.CreateSyntheticVersionlessInvalidInput();
        var diagnostic = files.ExpectFailure(ReferencePath(RuntimeFile), invalidInput);
        Check(diagnostic.Contains("no file version", StringComparison.Ordinal), "The synthetic valid managed PE did not reach file-version validation.");
    }

    /// <summary>Rejects a malformed later matching entry after earlier metadata was changed only in memory.</summary>
    [Test]
    public void InvalidLaterMatchingRuntimeAssetCannotPartiallyWrite()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        document["targets"]![TargetKey]![ProjectKey]!["runtime"]!["nested/WindowsBase.dll"] = null;
        files.Write(document);
        _ = files.ExpectFailure(ReferencePath(RuntimeFile));
    }

    /// <summary>Returns false and logs a diagnostic for a missing dependency file.</summary>
    [Test]
    public void MissingDependencyFileFailsThroughLoggingContract()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var invocation = CreateTask(files.DependencyFile, ReferencePath(RuntimeFile));
        Check(!invocation.Task.Execute(), "A missing dependency file unexpectedly succeeded.");
        Check(invocation.Engine.Errors.Count == 1, "The missing file must log exactly one error.");
        Check(invocation.Engine.Errors[0].Code == "RPF0012", "The missing file diagnostic must use RPF0012.");
        Check(!File.Exists(files.DependencyFile), "The missing dependency input was created.");
    }

    /// <summary>Preserves the original document when a valid long filename cannot acquire its temporary sibling.</summary>
    [Test]
    public void TemporaryWriteFailurePreservesOriginalBytes()
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var path = Path.Combine(files.DirectoryPath, new('d', LongFilenameLength));
        var original = Document().ToJsonString();
        File.WriteAllText(path, original);
        var invocation = CreateTask(path, ReferencePath(RuntimeFile));
        Check(!invocation.Task.Execute(), "A temporary sibling exceeding the filesystem filename limit unexpectedly succeeded.");
        Check(invocation.Engine.Errors.Count == 1, "A temporary write failure must log exactly one error.");
        Check(File.ReadAllText(path) == original, "A failed temporary write modified the original document.");
        Check(Directory.GetFiles(files.DirectoryPath).Length == 1, "A failed temporary write left a sibling behind.");
    }

    /// <summary>Applies one explicit malformed/stale version-field vector.</summary>
    /// <param name="asset">The synthetic runtime metadata.</param>
    /// <param name="shape">The vector name.</param>
    [SuppressMessage("Style", "SST1534", Justification = "RCS1111 and SST1525 require braces around multi-statement switch sections.")]
    private static void ApplyVersionShape(JsonObject asset, string shape)
    {
        switch (shape)
        {
            case "missing":
            {
                _ = asset.Remove(AssemblyVersionKey);
                _ = asset.Remove(FileVersionKey);
                break;
            }

            case "null":
            {
                asset[AssemblyVersionKey] = null;
                asset[FileVersionKey] = null;
                break;
            }

            case "number":
            {
                asset[AssemblyVersionKey] = 0;
                asset[FileVersionKey] = 0;
                break;
            }

            case "object":
            {
                asset[AssemblyVersionKey] = new JsonObject();
                asset[FileVersionKey] = new JsonObject();
                break;
            }

            case "assembly-only":
            {
                asset[AssemblyVersionKey] = "99.99.99.99";
                break;
            }

            case "file-only":
            {
                asset[FileVersionKey] = "99.99.99.99";
                break;
            }
        }
    }

    /// <summary>Adds graph shapes that cannot describe existing project runtime assets.</summary>
    /// <param name="document">The synthetic dependency graph.</param>
    private static void AddIgnoredGraphShapes(JsonObject document)
    {
        var libraries = document["libraries"]!.AsObject();
        var target = document["targets"]![TargetKey]!.AsObject();
        document["targets"]!["nonobject-target"] = null;
        libraries["nonobject-library"] = null;
        libraries["no-type"] = new JsonObject();
        libraries["nonobject-entry"] = JsonNode.Parse("""{"type":"project"}""");
        libraries["no-runtime"] = JsonNode.Parse("""{"type":"project"}""");
        libraries["nonobject-runtime"] = JsonNode.Parse("""{"type":"project"}""");
        target["nonobject-entry"] = null;
        target["no-runtime"] = new JsonObject();
        target["nonobject-runtime"] = JsonNode.Parse("""{"runtime":[]}""");
        target["no-library-metadata"] = new JsonObject();
    }
}

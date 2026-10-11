// Independently authored RPF build policy. No Microsoft implementation is copied.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace RPF.System.Xaml.Build
{
    /// <summary>Corrects SDK project runtime versions using resolved physical project assemblies.</summary>
    public sealed class RepairProjectRuntimeIdentity : Task
    {
        private const int MaximumAccessRetries = 50;
        private const int AccessRetryDelayMilliseconds = 20;

        [Required] public string DependencyFile { get; set; } = "";
        public ITaskItem[] References { get; set; } = Array.Empty<ITaskItem>();

        public override bool Execute()
        {
            try
            {
                Repair(DependencyFile, References.Select(item => item.ItemSpec));
                return true;
            }
            catch (Exception error)
            {
                Log.LogError(null, "RPF0012", null, DependencyFile, 0, 0, 0, 0,
                    "Cannot repair project runtime identity in '{0}': {1}", DependencyFile, error.Message);
                return false;
            }
        }

        // Kept independent of MSBuild items and logging so the file transformation
        // can also be exercised directly without loading any reference assembly.
        internal static bool Repair(string dependencyFile, IEnumerable<string> references)
        {
            string[] referencePaths = references.ToArray();
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    return RepairOnce(dependencyFile, referencePaths);
                }
                catch (Exception error) when (attempt < MaximumAccessRetries && IsTransientWindowsAccessFailure(error))
                {
                    // Parallel SDK targets can briefly hold the destination without delete sharing.
                    // Read and validate the latest document again instead of overwriting a stale snapshot.
                    Thread.Sleep(AccessRetryDelayMilliseconds);
                }
            }
        }

        private static bool IsTransientWindowsAccessFailure(Exception error)
        {
            if (!OperatingSystem.IsWindows() || !(error is IOException || error is UnauthorizedAccessException))
                return false;
            int code = error.HResult & 0xffff;
            return code == 5 || code == 32 || code == 33;
        }

        private static bool RepairOnce(string dependencyFile, IEnumerable<string> references)
        {
            string destination = Path.GetFullPath(dependencyFile);
            var root = JsonNode.Parse(File.ReadAllText(destination)) as JsonObject
                ?? throw new InvalidDataException("The dependency file must contain a JSON object.");
            var libraries = root["libraries"] as JsonObject
                ?? throw new InvalidDataException("The dependency file has no libraries object.");
            var targets = root["targets"] as JsonObject
                ?? throw new InvalidDataException("The dependency file has no targets object.");

            var physicalPaths = new HashSet<string>(StringComparer.Ordinal);
            var identities = new Dictionary<string, RuntimeIdentity>(StringComparer.OrdinalIgnoreCase);
            foreach (string reference in references)
            {
                string path = Path.GetFullPath(reference);
                if (!physicalPaths.Add(path)) continue;
                RuntimeIdentity identity = ReadIdentity(path);
                string filename = Path.GetFileName(path);
                if (identities.TryGetValue(filename, out RuntimeIdentity previous))
                {
                    if (previous.Hash != identity.Hash)
                        throw new InvalidDataException("Conflicting physical project references named '" + filename + "': '" + previous.Path + "' and '" + path + "'.");
                }
                else
                {
                    identities.Add(filename, identity);
                }
            }

            var projectLibraries = new HashSet<string>(StringComparer.Ordinal);
            foreach (var library in libraries)
            {
                if (library.Value is JsonObject metadata && (string)metadata["type"] == "project")
                    projectLibraries.Add(library.Key);
            }

            bool changed = false;
            foreach (var target in targets)
            {
                if (target.Value is not JsonObject targetLibraries) continue;
                foreach (var library in targetLibraries)
                {
                    if (!projectLibraries.Contains(library.Key)) continue;
                    if (library.Value is not JsonObject entry) continue;
                    if (entry["runtime"] is not JsonObject runtime) continue;
                    foreach (var asset in runtime)
                    {
                        string filename = Path.GetFileName(asset.Key.Replace('\\', '/'));
                        if (!filename.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!identities.TryGetValue(filename, out RuntimeIdentity identity)) continue;
                        var metadata = asset.Value as JsonObject
                            ?? throw new InvalidDataException("Project runtime asset '" + asset.Key + "' must contain a JSON object.");
                        changed |= SetVersion(metadata, "assemblyVersion", identity.AssemblyVersion);
                        changed |= SetVersion(metadata, "fileVersion", identity.FileVersion);
                    }
                }
            }

            if (!changed) return false;

            // Serialize only after all references and matching entries validate.
            // A unique sibling keeps replacement on the same filesystem. Cleanup
            // addresses only this invocation's exact temporary path.
            byte[] content = Encoding.UTF8.GetBytes(root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    output.Write(content);
                    output.Flush(flushToDisk: true);
                }
                File.Move(temporary, destination, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }
            return true;
        }

        private static bool SetVersion(JsonObject metadata, string name, string value)
        {
            if (metadata[name] is JsonValue existing && existing.TryGetValue<string>(out string current) && current == value)
                return false;
            metadata[name] = value;
            return true;
        }

        private static RuntimeIdentity ReadIdentity(string path)
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream, PEStreamOptions.LeaveOpen);
            MetadataReader metadata = pe.GetMetadataReader();
            string assemblyVersion = metadata.GetAssemblyDefinition().Version.ToString();
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
            if (string.IsNullOrEmpty(info.FileVersion))
                throw new InvalidDataException("Project reference has no file version: '" + path + "'.");
            string fileVersion = new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart).ToString();
            stream.Position = 0;
            string hash = Convert.ToHexString(SHA256.HashData(stream));
            return new RuntimeIdentity(path, assemblyVersion, fileVersion, hash);
        }

        private sealed class RuntimeIdentity
        {
            internal RuntimeIdentity(string path, string assemblyVersion, string fileVersion, string hash)
            {
                Path = path;
                AssemblyVersion = assemblyVersion;
                FileVersion = fileVersion;
                Hash = hash;
            }

            internal string Path { get; }
            internal string AssemblyVersion { get; }
            internal string FileVersion { get; }
            internal string Hash { get; }
        }
    }
}

// Independently authored RPF build policy. No Microsoft implementation is copied.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace RPF.System.Xaml.Build
{
    public sealed class ValidateExtensionsOwner : Task
    {
        [Required] public string AssetsFile { get; set; } = "";
        [Required] public string TargetFramework { get; set; } = "";
        public string NuGetTargetMoniker { get; set; } = "";
        public string RuntimeIdentifier { get; set; } = "";
        public string Backend { get; set; } = "";
        public string UseWpf { get; set; } = "";
        [Required] public string Phase { get; set; } = "";
        public string DepsFile { get; set; } = "";
        public ITaskItem[] Files { get; set; } = Array.Empty<ITaskItem>();

        private const string FileName = "System.Windows.Extensions.dll";
        private const string Owner = "RPF.System.Xaml/";
        private const string Identity = "System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51";

        public override bool Execute()
        {
            try
            {
                if (Backend.Contains("WindowsWpf", StringComparison.OrdinalIgnoreCase) || string.Equals(UseWpf, "true", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("RPF.System.Xaml is a Portable package and cannot enter a native WindowsWpf closure. Remove the explicit/transitive Portable provider or isolate the applications.");

                var framework = TargetFramework.Split('-')[0];
                var expectedHash = ApprovedHash(framework);
                var expectedAsset = "lib/" + framework + "/" + FileName;
                var root = JsonNode.Parse(File.ReadAllText(AssetsFile));
                {
                    var targetName = TargetFramework + (RuntimeIdentifier.Length == 0 ? "" : "/" + RuntimeIdentifier);
                    var target = root["targets"]?[targetName] as JsonObject;
                    // NuGet normalizes platform versions, e.g. a project's
                    // net10.0-windows alias becomes net10.0-windows7.0 in targets.
                    if (target == null && root["project"]?["frameworks"] is JsonObject frameworks)
                    {
                        foreach (var entry in frameworks)
                        {
                            if ((string)entry.Value?["targetAlias"] != TargetFramework) continue;
                            targetName = entry.Key + (RuntimeIdentifier.Length == 0 ? "" : "/" + RuntimeIdentifier);
                            target = root["targets"]?[targetName] as JsonObject;
                        }
                    }
                    if (target == null)
                    {
                        targetName = NuGetTargetMoniker + (RuntimeIdentifier.Length == 0 ? "" : "/" + RuntimeIdentifier);
                        target = root["targets"]?[targetName] as JsonObject;
                        if (target == null)
                            throw new InvalidDataException("The exact restored target is missing: " + TargetFramework + "/" + RuntimeIdentifier + ". Restore this target before building.");
                    }

                    var compile = new List<string>();
                    var runtime = new List<string>();
                    foreach (var library in target)
                    {
                        foreach (var kind in new[] { "compile", "runtime", "runtimeTargets" })
                        {
                            var group = library.Value[kind] as JsonObject;
                            if (group == null) continue;
                            foreach (var asset in group)
                            {
                                if (!IsExtensions(asset.Key)) continue;
                                var path = ResolvePackageFile(root, library.Key, asset.Key);
                                var actual = Describe(path);
                                if (!library.Key.StartsWith(Owner, StringComparison.OrdinalIgnoreCase) || asset.Key != expectedAsset)
                                    throw new InvalidDataException("Competing provider " + library.Key + " [" + kind + "] " + asset.Key + " (" + actual + "). Approved provider is RPF.System.Xaml " + expectedAsset + " SHA256=" + expectedHash + ". Even identical duplicate providers are rejected by the initial policy. Remove/exclude the competing package's compile AND runtime assets at its reference, or isolate it; RPF never silently overrides its version.");
                                VerifyFile(path, expectedHash);
                                (kind == "compile" ? compile : runtime).Add(library.Key + ":" + asset.Key);
                            }
                        }
                    }
                    RequireOne(compile, "restored compile contract");
                    RequireOne(runtime, "restored runtime owner");
                }

                if (Phase == "References" || Phase == "Publish")
                {
                    var paths = Files.Where(item => IsExtensions(item.ItemSpec))
                        .Select(item => Path.GetFullPath(item.ItemSpec)).Distinct(StringComparer.Ordinal).ToArray();
                    RequireOne(paths, Phase + " file");
                    VerifyFile(paths[0], expectedHash);
                    if (Phase == "Publish")
                    {
                        var item = Files.First(value => Path.GetFullPath(value.ItemSpec) == paths[0]);
                        var relative = item.GetMetadata("RelativePath").Replace('\\', '/');
                        if (!IsAppLocal(relative)) throw new InvalidDataException("Published Extensions owner must be app-local " + FileName + ", got " + relative + ".");
                    }
                }
                else if (Phase == "Deps")
                {
                    var deps = JsonNode.Parse(File.ReadAllText(DepsFile));
                    {
                        var name = (string)deps["runtimeTarget"]["name"];
                        var selected = (JsonObject)deps["targets"][name];
                        var owners = new List<string>();
                        foreach (var library in selected)
                        {
                            foreach (var kind in new[] { "runtime", "runtimeTargets" })
                            {
                                var runtime = library.Value[kind] as JsonObject;
                                if (runtime == null) continue;
                                foreach (var asset in runtime)
                                {
                                    if (!IsExtensions(asset.Key)) continue;
                                    if (!library.Key.StartsWith(Owner, StringComparison.OrdinalIgnoreCase) || asset.Key != expectedAsset || kind != "runtime")
                                        throw new InvalidDataException("Deps owner disagrees with restored approved owner: " + library.Key + " " + asset.Key + " [" + kind + "].");
                                    owners.Add(library.Key + ":" + asset.Key);
                                }
                            }
                        }
                        RequireOne(owners, "deps runtime owner");
                    }
                }
                else if (Phase != "Assets") throw new InvalidDataException("Unknown owner-validation phase: " + Phase);

                return true;
            }
            catch (Exception error)
            {
                Log.LogError(null, "RPF0011", null, AssetsFile, 0, 0, 0, 0,
                    "System.Windows.Extensions ownership conflict for {0}/{1} during {2}: {3}", TargetFramework, RuntimeIdentifier, Phase, error.Message);
                return false;
            }
        }

        private static bool IsExtensions(string path) => string.Equals(Path.GetFileName(path.Replace('\\', '/')), FileName, StringComparison.OrdinalIgnoreCase);

        // A macOS application keeps its assemblies inside the bundle, beside the publish directory.
        private bool IsAppLocal(string relative) => relative == FileName
            || (TargetFramework.Contains("-macos", StringComparison.Ordinal) && relative.EndsWith(".app/Contents/MonoBundle/" + FileName, StringComparison.Ordinal));

        private static void RequireOne(IEnumerable<string> rows, string kind)
        {
            var values = rows.Distinct(StringComparer.Ordinal).ToArray();
            if (values.Length != 1) throw new InvalidDataException("Expected one " + kind + ", found " + values.Length + ": " + string.Join("; ", values) + ".");
        }

        private static string ResolvePackageFile(JsonNode root, string library, string asset)
        {
            var metadata = root["libraries"]?[library];
            if (metadata == null || (string)metadata["type"] != "package")
                throw new InvalidDataException("Unexpected non-package Extensions provider: " + library + ".");
            var relative = (string)metadata["path"];
            foreach (var folder in (JsonObject)root["packageFolders"])
            {
                var path = Path.GetFullPath(Path.Combine(folder.Key, relative, asset));
                if (File.Exists(path)) return path;
            }
            throw new FileNotFoundException("Missing restored Extensions provider " + library + ": " + asset);
        }

        private static string Describe(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return path + ", SHA256=" + BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        private static void VerifyFile(string path, string expected)
        {
            var actual = Describe(path);
            if (AssemblyName.GetAssemblyName(path).FullName != Identity || !actual.EndsWith("SHA256=" + expected, StringComparison.Ordinal))
                throw new InvalidDataException("Unapproved physical Extensions owner: " + actual + "; expected " + Identity + " SHA256=" + expected + ".");
        }

        private static string ApprovedHash(string framework)
        {
            switch (framework)
            {
                case "net10.0":
                case "net11.0": return "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9";
                default: throw new InvalidDataException("Unreviewed Extensions consumer target: " + framework);
            }
        }
    }
}

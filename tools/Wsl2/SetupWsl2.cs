#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
try
{
    await new RPF.Tools.Installer(Console.Out, Console.Error, TimeProvider.System).Run(args);
    return 0;
}
catch (Exception exception)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}

namespace RPF.Tools
{
    /// <summary>Creates, imports and verifies an isolated Fedora testing distribution.</summary>
    /// <param name = "output">The command output writer.</param>
    /// <param name = "error">The diagnostics writer.</param>
    /// <param name = "clock">The manifest timestamp clock.</param>
    internal sealed partial class Installer(TextWriter output, TextWriter error, TimeProvider clock)
    {
        /// <summary>The WSL distribution selector.</summary>
        private const string Distribution = "--distribution";

        /// <summary>The WSL executable selector.</summary>
        private const string Exec = "--exec";

        /// <summary>The WSL user selector.</summary>
        private const string UserOption = "--user";

        /// <summary>The create action.</summary>
        private const string Create = "Create";

        /// <summary>The import action.</summary>
        private const string Import = "Import";

        /// <summary>The verification action.</summary>
        private const string VerifyAction = "Verify";

        /// <summary>The manifest schema key.</summary>
        private const string Schema = "schemaVersion";

        /// <summary>The profile digest key.</summary>
        private const string ProfileDigest = "profileSha256";

        /// <summary>The archive digest key.</summary>
        private const string ImageDigest = "imageSha256";

        /// <summary>The package digest key.</summary>
        private const string InventoryDigest = "rpmInventorySha256";

        /// <summary>The pinned image digest key.</summary>
        private const string Sha256 = "sha256";

        /// <summary>The installed verification helper.</summary>
        private const string LinuxProfile = "/opt/rpf/setup/wsl2/profile.json";

        /// <summary>The installed setup inventory.</summary>
        private const string LinuxInventory = "/home/rpf/rpf-setup/verification.json";

        /// <summary>The shared download connection pool.</summary>
        private static readonly HttpClient Client = new();

        /// <summary>The parsed command options.</summary>
        private readonly Dictionary<string, string> _options = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>The selected distribution.</summary>
        private string _distro = "RPF-Fedora45-Dev";

        /// <summary>The current profile digest.</summary>
        private string _profileHash = string.Empty;

        /// <summary>The selected setup action.</summary>
        private string _action = Create;

        /// <summary>The distribution disk directory.</summary>
        private string _install = string.Empty;

        /// <summary>The validation source directory.</summary>
        private string _setupRoot = string.Empty;

        /// <summary>The optional exported bundle.</summary>
        private string? _bundle;

        /// <summary>The optional bundle manifest.</summary>
        private string? _manifestPath;

        /// <summary>The optional local base image.</summary>
        private string? _image;

        /// <summary>The trusted manifest digest.</summary>
        private string? _manifestHash;

        /// <summary>The pinned setup profile.</summary>
        private JsonObject _profile = new();

        /// <summary>The pinned Fedora image profile.</summary>
        private JsonObject _fedora = new();

        /// <summary>The verified import manifest.</summary>
        private JsonObject? _manifest;

        /// <summary>Whether to validate without importing or downloading.</summary>
        private bool _preview;

        /// <summary>Runs the requested guarded installation action.</summary>
        /// <param name = "arguments">The arguments input.</param>
        /// <returns>The operation result.</returns>
        internal async Task Run(string[] arguments)
        {
            if (!await Parse(arguments))
            {
                return;
            }

            LoadProfile();
            ResolvePaths();
            ValidateOptions();
            ValidateBundle();
            var distros = (await Wsl("--list", "--quiet")).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var exists = distros.Contains(_distro, StringComparer.OrdinalIgnoreCase);
            if (_action == VerifyAction)
            {
                await VerifyExisting(exists);
                return;
            }

            ValidateNewDistribution(exists);
            if (_preview)
            {
                await output.WriteLineAsync($"What if: {_action} Fedora 45 KDE testing environment {_distro} at {_install}");
                return;
            }

            await Provision();
        }

        /// <summary>Reports missing WSL installation instructions.</summary>
        /// <param name = "process">The process input.</param>
        private static void StartWsl(Process process)
        {
            try
            {
                _ = process.Start();
            }
            catch (System.ComponentModel.Win32Exception exception)
            {
                throw new InvalidOperationException("Install current WSL first: wsl --install --no-distribution. Restart Windows if requested, then rerun.", exception);
            }
        }

        /// <summary>Includes both captured channels when a query fails.</summary>
        /// <param name = "process">The process input.</param>
        /// <param name = "arguments">The arguments input.</param>
        /// <param name = "captured">The captured input.</param>
        /// <param name = "diagnostics">The diagnostics input.</param>
        private static void CheckExit(Process process, string[] arguments, string captured, string diagnostics)
        {
            if (process.ExitCode == 0)
            {
                return;
            }

            throw new InvalidOperationException($"wsl.exe failed (exit {process.ExitCode}): {string.Join(' ', arguments)}\n{captured}\n{diagnostics}");
        }

        /// <summary>Finds the original source path independent of the working directory.</summary>
        /// <param name = "path">The path input.</param>
        /// <returns>The operation result.</returns>
        private static string SourceFile([CallerFilePath] string path = "") => path;

        /// <summary>Hashes large images without loading them into memory.</summary>
        /// <param name = "path">The path input.</param>
        /// <returns>The operation result.</returns>
        private static string Hash(string path)
        {
            using var stream = File.OpenRead(path);
            return Convert.ToHexStringLower(SHA256.HashData(stream));
        }

        /// <summary>Compares normalized digests without exposing bytewise timing.</summary>
        /// <param name = "left">The left input.</param>
        /// <param name = "right">The right input.</param>
        /// <returns>The operation result.</returns>
        private static bool SameDigest(string left, string right) =>
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(left.ToLowerInvariant()), Encoding.ASCII.GetBytes(right.ToLowerInvariant()));

        /// <summary>Reads a JSON object without reflection-based serialization.</summary>
        /// <param name = "path">The path input.</param>
        /// <returns>The operation result.</returns>
        private static JsonObject ReadJson(string path) => JsonNode.Parse(File.ReadAllText(path))?.AsObject() ?? throw new InvalidDataException("Expected JSON object.");

        /// <summary>Reads a required string property.</summary>
        /// <param name = "node">The node input.</param>
        /// <param name = "propertyName">The required JSON property.</param>
        /// <returns>The operation result.</returns>
        private static string Text(JsonNode node, string propertyName) => node[propertyName]?.GetValue<string>() ?? throw new InvalidDataException($"Missing {propertyName}.");

        /// <summary>Rejects linked paths, including dangling links and linked ancestors.</summary>
        /// <param name = "path">The path input.</param>
        private static void Ordinary(string path)
        {
            for (string? cursor = Path.GetFullPath(path); cursor is not null; cursor = Path.GetDirectoryName(cursor))
            {
                try
                {
                    if ((File.GetAttributes(cursor) & FileAttributes.ReparsePoint) != 0)
                    {
                        throw new IOException($"Refusing a linked path: {cursor}");
                    }
                }
                catch (FileNotFoundException)
                {
                }
                catch (DirectoryNotFoundException)
                {
                }
            }
        }

        /// <summary>Refuses overwriting any existing output.</summary>
        /// <param name = "path">The path input.</param>
        private static void NewOutput(string path)
        {
            Ordinary(path);
            if (!(File.Exists(path) || Directory.Exists(path)))
            {
                return;
            }

            throw new IOException($"Output already exists; it will not be overwritten: {path}");
        }

        /// <summary>Checks an exact directory or its descendants with Windows path semantics.</summary>
        /// <param name = "path">The path input.</param>
        /// <param name = "directory">The directory input.</param>
        /// <returns>The operation result.</returns>
        private static bool Within(string path, string directory) =>
            path.Equals(directory, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith($"{Path.TrimEndingDirectorySeparator(directory)}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);

        /// <summary>Matches isolated distribution names.</summary>
        /// <returns>The operation result.</returns>
        [GeneratedRegex("^RPF-[A-Za-z0-9][A-Za-z0-9_.-]{0,50}$", RegexOptions.CultureInvariant)]
        private static partial Regex DistroPattern();

        /// <summary>Matches SHA-256 hexadecimal digests.</summary>
        /// <returns>The operation result.</returns>
        [GeneratedRegex("^[a-fA-F0-9]{64}$", RegexOptions.CultureInvariant)]
        private static partial Regex DigestPattern();

        /// <summary>Parses options while retaining case-insensitive command behavior.</summary>
        /// <param name = "arguments">The arguments input.</param>
        /// <returns>The operation result.</returns>
        private async Task<bool> Parse(string[] arguments)
        {
            for (var index = 0; index < arguments.Length; index++)
            {
                var optionName = arguments[index].ToLowerInvariant();
                if (optionName is "--help" or "-h")
                {
                    await output.WriteLineAsync("Create, import or verify an isolated Fedora 45 KDE WSL2 environment.");
                    await output.WriteLineAsync("Options: --action Create|Import|Verify --distro-name NAME --install-location PATH --image-path PATH");
                    await output.WriteLineAsync("         --bundle-path PATH --manifest-path PATH --manifest-sha256 HEX --what-if");
                    return false;
                }

                if (optionName == "--what-if")
                {
                    _preview = true;
                    continue;
                }

                index++;
                AddOption(optionName, arguments, index);
            }

            return true;
        }

        /// <summary>Rejects unknown, incomplete or repeated options.</summary>
        /// <param name = "optionName">The command-line option name.</param>
        /// <param name = "arguments">The arguments input.</param>
        /// <param name = "index">The index input.</param>
        private void AddOption(string optionName, string[] arguments, int index)
        {
            if (!(optionName is not ("--action" or "--distro-name" or "--install-location" or "--image-path" or "--bundle-path" or "--manifest-path" or "--manifest-sha256") ||
                index >= arguments.Length || !_options.TryAdd(optionName, arguments[index])))
            {
                return;
            }

            throw new ArgumentException($"Unknown, duplicate or incomplete option: {optionName}");
        }

        /// <summary>Loads the pinned profile after checking host compatibility.</summary>
        private void LoadProfile()
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException("Run this installer on Windows.");
            }

            if (RuntimeInformation.OSArchitecture != Architecture.X64)
            {
                throw new PlatformNotSupportedException("This reference profile requires an x64 Windows host.");
            }

            _setupRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(SourceFile())!, "../../validation"));
            var profilePath = Path.Combine(_setupRoot, "wsl2/profile.json");
            _profile = ReadJson(profilePath);
            _profileHash = Hash(profilePath);
            _fedora = _profile["fedora"]!.AsObject();
            if (!(_profile[Schema]?.GetValue<int>() != 1 || Text(_profile, "architecture") != "x86_64" || Text(_fedora, "version") != "45"))
            {
                return;
            }

            throw new InvalidDataException("Unsupported Fedora setup profile.");
        }

        /// <summary>Resolves installation and artifact paths.</summary>
        private void ResolvePaths()
        {
            _action = (Get("--action") ?? Create).ToUpperInvariant() switch
            {
                "CREATE" => Create,
                "IMPORT" => Import,
                "VERIFY" => VerifyAction,
                _ => throw new ArgumentException("Action must be Create, Import or Verify."),
            };
            _distro = Get("--distro-name") ?? _distro;
            if (!DistroPattern().IsMatch(_distro))
            {
                throw new ArgumentException("DistroName must match RPF-[A-Za-z0-9][A-Za-z0-9_.-]{0,50}.");
            }

            var defaultInstall = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RPF", "WSL", _distro);
            _install = Path.GetFullPath(Get("--install-location") ?? defaultInstall);
            Ordinary(_install);
            if (Within(_install, Path.GetDirectoryName(_setupRoot)!))
            {
                throw new IOException("Keep WSL disks outside the repository checkout.");
            }

            _bundle = FullOption("--bundle-path");
            _manifestPath = FullOption("--manifest-path");
            if (_manifestPath is null && _bundle is not null)
            {
                _manifestPath = $"{_bundle}.manifest.json";
            }

            _image = Get("--image-path");
            _manifestHash = Get("--manifest-sha256");
        }

        /// <summary>Validates artifact paths and action-specific options.</summary>
        private void ValidateOptions()
        {
            ValidateArtifactPaths();
            if (_manifestHash is not null && (_action != Import || !DigestPattern().IsMatch(_manifestHash)))
            {
                throw new ArgumentException("ManifestSha256 is only valid with Import and must contain 64 hexadecimal digits.");
            }

            if (_action != Create && _image is not null)
            {
                throw new ArgumentException("ImagePath is only valid with Create.");
            }

            if (!(_action == VerifyAction && _bundle is not null))
            {
                return;
            }

            throw new ArgumentException("Verify does not accept a bundle.");
        }

        /// <summary>Rejects linked and colliding bundle output paths.</summary>
        private void ValidateArtifactPaths()
        {
            if (_bundle is not null)
            {
                Ordinary(_bundle);
            }

            if (_manifestPath is not null)
            {
                Ordinary(_manifestPath);
                if (_bundle is null)
                {
                    throw new ArgumentException("ManifestPath requires BundlePath.");
                }
            }

            if (_bundle is null)
            {
                return;
            }

            if (_bundle.Equals(_manifestPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Bundle and manifest must be different files.");
            }

            if (!(Within(_bundle, _install) || Within(_manifestPath!, _install)))
            {
                return;
            }

            throw new IOException("Bundle and manifest must be outside the distribution installation directory.");
        }

        /// <summary>Authenticates an import or guards prospective export files.</summary>
        private void ValidateBundle()
        {
            if (_action == Import)
            {
                AuthenticateBundle();
            }
            else if (_action == Create && _bundle is not null)
            {
                NewOutput(_bundle);
                NewOutput(_manifestPath!);
            }
        }

        /// <summary>Authenticates a bundle before WSL registration.</summary>
        private void AuthenticateBundle()
        {
            if (_bundle is null || !File.Exists(_bundle) || !File.Exists(_manifestPath))
            {
                throw new IOException("Import requires an existing bundle and its manifest.");
            }

            if (_manifestHash is null)
            {
                throw new ArgumentException("Import requires ManifestSha256 obtained through a trusted channel.");
            }

            if (!SameDigest(Hash(_manifestPath!), _manifestHash))
            {
                throw new InvalidDataException("Manifest checksum mismatch.");
            }

            _manifest = ReadJson(_manifestPath!);
            ValidateManifest();
            if (SameDigest(Hash(_bundle), Text(_manifest, ImageDigest)))
            {
                return;
            }

            throw new InvalidDataException("Bundle checksum mismatch. No distribution was imported.");
        }

        /// <summary>Checks the manifest schema, profile and digest forms.</summary>
        private void ValidateManifest()
        {
            if (!(_manifest![Schema]?.GetValue<int>() != 1 ||
                !SameDigest(Text(_manifest, ProfileDigest), _profileHash) ||
                !DigestPattern().IsMatch(Text(_manifest, ImageDigest)) || !DigestPattern().IsMatch(Text(_manifest, InventoryDigest))))
            {
                return;
            }

            throw new InvalidDataException("Bundle manifest does not match this setup profile.");
        }

        /// <summary>Verifies an installed distribution without reprovisioning it.</summary>
        /// <param name = "exists">The exists input.</param>
        /// <returns>The operation result.</returns>
        private async Task VerifyExisting(bool exists)
        {
            if (!exists)
            {
                throw new InvalidOperationException($"Distribution not installed: {_distro}");
            }

            if (_preview)
            {
                return;
            }

            await output.WriteLineAsync((await Verify()).ToJsonString());
        }

        /// <summary>Refuses existing installations and checks a supplied base image.</summary>
        /// <param name = "exists">The exists input.</param>
        private void ValidateNewDistribution(bool exists)
        {
            if (exists)
            {
                throw new InvalidOperationException($"Distribution already exists; it will not be replaced: {_distro}");
            }

            NewOutput(_install);
            if (_image is null)
            {
                return;
            }

            _image = Path.GetFullPath(_image);
            Ordinary(_image);
            if (!File.Exists(_image))
            {
                throw new IOException("ImagePath must name a downloaded Fedora WSL image.");
            }

            if (SameDigest(Hash(_image), Text(_fedora, Sha256)))
            {
                return;
            }

            throw new InvalidDataException("Fedora image checksum mismatch. No distribution was imported.");
        }

        /// <summary>Imports, configures and verifies only the new distribution.</summary>
        /// <returns>The operation result.</returns>
        private async Task Provision()
        {
            if (_action == Create && _image is null)
            {
                _image = await DownloadImage();
            }

            _ = Directory.CreateDirectory(Path.GetDirectoryName(_install)!);
            _ = await WslOutput("--import", _distro, _install, _action == Import ? _bundle! : _image!, "--version", "2");
            if (_action == Create)
            {
                await Configure();
            }

            // Restart only the distribution newly imported by this invocation.
            _ = await WslOutput("--terminate", _distro);
            _ = await WslOutput(Distribution, _distro, UserOption, "rpf", Exec, "mkdir", "-p", "/home/rpf/rpf-setup");
            var inventory = await Verify();
            if (_action == Import && !SameDigest(Text(inventory, InventoryDigest), Text(_manifest!, InventoryDigest)))
            {
                throw new InvalidDataException("Imported package inventory differs from the reference bundle. The distribution was retained for inspection.");
            }

            if (_action == Create && _bundle is not null)
            {
                await Export(inventory);
            }

            await output.WriteLineAsync($"Ready: wsl --distribution {_distro} --user rpf");
            await output.WriteLineAsync("Clone the repository inside /home/rpf, then run bash validation/RunLinuxSession.sh dotnet run tools/Build.cs -- verify");
        }

        /// <summary>Downloads a pinned image without overwriting existing downloads.</summary>
        /// <returns>The operation result.</returns>
        private async Task<string> DownloadImage()
        {
            var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RPF", "Downloads");
            Ordinary(cache);
            _ = Directory.CreateDirectory(cache);
            var path = Path.Combine(cache, $"{Text(_profile, "id")}-base.wsl");
            Ordinary(path);
            if (!File.Exists(path))
            {
                await DownloadNewImage(path);
            }

            if (!SameDigest(Hash(path), Text(_fedora, Sha256)))
            {
                throw new InvalidDataException("Cached Fedora checksum mismatch; the existing file was preserved.");
            }

            return path;
        }

        /// <summary>Retains invalid downloads for diagnosis.</summary>
        /// <param name = "path">The path input.</param>
        /// <returns>The operation result.</returns>
        private async Task DownloadNewImage(string path)
        {
            var partial = $"{path}.download-{Guid.NewGuid():N}";
            await using (var download = await Client.GetStreamAsync(new Uri(Text(_fedora, "imageUrl"))))
            await using (var target = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await download.CopyToAsync(target);
            }

            if (!SameDigest(Hash(partial), Text(_fedora, Sha256)))
            {
                throw new InvalidDataException($"Downloaded Fedora checksum mismatch (including possible HTML download denial). File retained: {partial}. Use --image-path with a verified download.");
            }

            File.Move(partial, path, false);
        }

        /// <summary>Copies helpers using positional shell arguments and configures Fedora.</summary>
        /// <returns>The operation result.</returns>
        private async Task Configure()
        {
            var sources = (await Wsl(Distribution, _distro, UserOption, "root", Exec, "wslpath", "-a", "-u", _setupRoot)).Trim();
            const string copy = "set -euo pipefail; install -d -m 755 /opt/rpf/setup/wsl2; " +
                "for file in SetupWsl2.sh ConfigureWsl2.sh VerifyWsl2.sh RunLinuxSession.sh; do " +
                "install -m 755 \"$1/$file\" \"/opt/rpf/setup/$file\"; done; " +
                "install -m 755 \"$1/wsl2/SealWsl2.sh\" /opt/rpf/setup/wsl2/SealWsl2.sh; " +
                "install -m 644 \"$1/wsl2/profile.json\" /opt/rpf/setup/wsl2/profile.json; " +
                "install -m 644 \"$1/../LICENSE\" /opt/rpf/setup/LICENSE";
            _ = await WslOutput(Distribution, _distro, UserOption, "root", Exec, "bash", "-c", copy, "rpf-setup", sources);
            _ = await WslOutput(Distribution, _distro, UserOption, "root", Exec, "bash", "/opt/rpf/setup/ConfigureWsl2.sh", "--profile", LinuxProfile);
        }

        /// <summary>Checks the default user and complete installed native environment.</summary>
        /// <returns>The operation result.</returns>
        private async Task<JsonObject> Verify()
        {
            var user = (await Wsl(Distribution, _distro, Exec, "id", "-un")).Trim();
            if (user != "rpf")
            {
                throw new InvalidDataException($"Expected default user rpf, found {user}");
            }

            _ = await WslOutput(
                Distribution,
                _distro,
                UserOption,
                "rpf",
                Exec,
                "bash",
                "/opt/rpf/setup/VerifyWsl2.sh",
                "--profile",
                LinuxProfile,
                "--output",
                LinuxInventory,
                "--session-runner",
                "/opt/rpf/setup/RunLinuxSession.sh");
            var inventory = JsonNode.Parse(await Wsl(Distribution, _distro, UserOption, "rpf", Exec, "cat", "--", LinuxInventory))!.AsObject();
            if (inventory["passed"]?.GetValue<bool>() != true || !SameDigest(Text(inventory, ProfileDigest), _profileHash))
            {
                throw new InvalidDataException("The imported distribution does not pass the bundled profile verification.");
            }

            return inventory;
        }

        /// <summary>Exports only this invocation's new distribution and creates its manifest.</summary>
        /// <param name = "inventory">The inventory input.</param>
        /// <returns>The operation result.</returns>
        private async Task Export(JsonObject inventory)
        {
            NewOutput(_bundle!);
            NewOutput(_manifestPath!);
            _ = await WslOutput(Distribution, _distro, UserOption, "root", Exec, "bash", "/opt/rpf/setup/wsl2/SealWsl2.sh");
            _ = await WslOutput("--terminate", _distro);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(_bundle!)!);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(_manifestPath!)!);
            _ = await WslOutput("--export", _distro, _bundle!);
            var result = new JsonObject
            {
                [Schema] = 1,
                ["profileId"] = Text(_profile, "id"),
                [ProfileDigest] = _profileHash,
                [ImageDigest] = Hash(_bundle!),
                [InventoryDigest] = Text(inventory, InventoryDigest),
                ["createdUtc"] = clock.GetUtcNow().ToString("O"),
                ["softwareInventory"] = inventory,
            };
            await using (var stream = new FileStream(_manifestPath!, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await using (var writer = new StreamWriter(stream))
            {
                await writer.WriteLineAsync(result.ToJsonString());
            }

            await output.WriteLineAsync($"Reference bundle: {_bundle}");
            await output.WriteLineAsync($"Manifest: {_manifestPath} (share its checksum through a trusted channel)");
            await output.WriteLineAsync($"Manifest SHA256: {Hash(_manifestPath!)}");
        }

        /// <summary>Captures query output for parsing.</summary>
        /// <param name = "arguments">The arguments input.</param>
        /// <returns>The operation result.</returns>
        private Task<string> Wsl(params string[] arguments) => WslCore(false, arguments);

        /// <summary>Streams action output directly to inherited output handles.</summary>
        /// <param name = "arguments">The arguments input.</param>
        /// <returns>The operation result.</returns>
        private Task<string> WslOutput(params string[] arguments) => WslCore(true, arguments);

        /// <summary>Executes WSL without shell interpolation.</summary>
        /// <param name = "streamOutput">The streamOutput input.</param>
        /// <param name = "arguments">The arguments input.</param>
        /// <returns>The operation result.</returns>
        private async Task<string> WslCore(bool streamOutput, string[] arguments)
        {
            using var process = new Process
            {
                StartInfo = new("wsl.exe")
                {
                    RedirectStandardOutput = !streamOutput,
                    RedirectStandardError = !streamOutput,
                    UseShellExecute = false,
                },
            };
            foreach (var argument in arguments)
            {
                process.StartInfo.ArgumentList.Add(argument);
            }

            StartWsl(process);
            if (streamOutput)
            {
                await process.WaitForExitAsync();
                CheckExit(process, arguments, string.Empty, string.Empty);
                return string.Empty;
            }

            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            var captured = (await stdout).Replace("\0", string.Empty);
            var diagnostics = await stderr;
            if (diagnostics.Length > 0)
            {
                await error.WriteAsync(diagnostics);
            }

            CheckExit(process, arguments, captured, diagnostics);
            return captured;
        }

        /// <summary>Reads an optional command value.</summary>
        /// <param name = "optionName">The command-line option name.</param>
        /// <returns>The operation result.</returns>
        private string? Get(string optionName) => _options.GetValueOrDefault(optionName);

        /// <summary>Resolves an optional path.</summary>
        /// <param name = "optionName">The command-line option name.</param>
        /// <returns>The operation result.</returns>
        private string? FullOption(string optionName) => Get(optionName) is { } value ? Path.GetFullPath(value) : null;
    }
}

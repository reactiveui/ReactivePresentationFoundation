// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

return await RPF.Tools.Release.Execute(args);

namespace RPF.Tools
{
    /// <summary>Plans releases and verifies, signs, and publishes their packages.</summary>
    internal static class Release
    {
        /// <summary>The private signing session environment variable.</summary>
        private const string RuntimeDirectory = "XDG_RUNTIME_DIR";

        /// <summary>The number of hexadecimal digits in a SHA256 fingerprint.</summary>
        private const int FingerprintLength = 64;

        /// <summary>Runs a release operation, reporting failures without secret values.</summary>
        /// <param name="args">The operation followed by its arguments.</param>
        /// <returns>Zero on success, or one on failure.</returns>
        internal static async Task<int> Execute(string[] args)
        {
            try
            {
                ArgumentOutOfRangeException.ThrowIfZero(args.Length);
                var operation = args[0] switch
                {
                    "version" when args.Length == 3 => Plan(args[1], args[2]),
                    "sign" when args.Length == 3 => Sign(args[1], args[2]),
                    "verify" when args.Length == 3 => Verify(Packages(args[1], args[2]), Fingerprint()),
                    "publish" when args.Length == 3 => Publish(args[1], args[2]),
                    "release" when args.Length == 5 => CreateRelease(args[1], args[2], args[3], args[4]),
                    _ => throw new ArgumentException("Usage: Release.cs version bump channel | sign/verify/publish directory version | release directory version sha prerelease")
                };
                await operation;

                return 0;
            }
            catch (Exception error)
            {
                await Console.Error.WriteLineAsync(Redact(error.Message));
                return 1;
            }
        }

        /// <summary>Computes the next globally unused version from release tags.</summary>
        /// <param name="bump">The patch, minor, or major release increment.</param>
        /// <param name="channel">The stable or prerelease channel.</param>
        /// <returns>A task completing after version planning.</returns>
        private static async Task Plan(string bump, string channel)
        {
            ValidatePlan(bump, channel);

            var sha = (await Run("git", ["rev-parse", "HEAD"])).Trim();
            var tags = (await Run("git", ["tag", "--list", "v*"])).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var baseline = Baseline(tags);
            var core = bump switch
            {
                "major" => new Version(checked(baseline.Major + 1), 0, 0),
                "minor" => new Version(baseline.Major, checked(baseline.Minor + 1), 0),
                _ => new Version(baseline.Major, baseline.Minor, checked(baseline.Build + 1))
            };
            var version = channel == "none" ? core.ToString() : Prerelease(tags, core, channel);

            if (Array.IndexOf(tags, $"v{version}") >= 0)
            {
                throw new InvalidOperationException("Release tag already exists.");
            }

            var output = $"version={version}\ntag=v{version}\nprerelease={(channel != "none" ? "true" : "false")}\nsha={sha}\n";
            await File.AppendAllTextAsync(Required("GITHUB_OUTPUT"), output);
            await Console.Out.WriteLineAsync($"Release baseline v{baseline}; planned v{version} at {sha}.");
        }

        /// <summary>Validates the supported release inputs.</summary>
        /// <param name="bump">The release increment.</param>
        /// <param name="channel">The release channel.</param>
        private static void ValidatePlan(string bump, string channel)
        {
            _ = bump is "patch" or "minor" or "major" && channel is "none" or "alpha" or "beta" or "rc"
                ? true
                : throw new ArgumentException("Invalid release bump or channel.");
        }

        /// <summary>Finds the greatest stable release tag or the minimum version.</summary>
        /// <param name="tags">All repository version tags.</param>
        /// <returns>The stable release baseline.</returns>
        private static Version Baseline(string[] tags)
        {
            var baseline = new Version(0, 1, 0);
            foreach (var tag in tags)
            {
                if (tag.StartsWith('v') && Version.TryParse(tag.AsSpan(1), out var parsed) && parsed.Build >= 0 && parsed.Revision < 0 && parsed > baseline)
                {
                    baseline = parsed;
                }
            }

            return baseline;
        }

        /// <summary>Allocates the next prerelease number for the channel.</summary>
        /// <param name="tags">All repository version tags.</param>
        /// <param name="core">The stable release version.</param>
        /// <param name="channel">The prerelease identifier.</param>
        /// <returns>The next prerelease version.</returns>
        private static string Prerelease(string[] tags, Version core, string channel)
        {
            var prefix = $"v{core}-{channel}.";
            var maximum = 0;
            foreach (var tag in tags)
            {
                if (tag.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(tag.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
                {
                    maximum = Math.Max(maximum, number);
                }
            }

            return $"{core}-{channel}.{checked(maximum + 1).ToString(CultureInfo.InvariantCulture)}";
        }

        /// <summary>Validates the complete first-party package set and version.</summary>
        /// <param name="directory">The downloaded package directory.</param>
        /// <param name="version">The planned version.</param>
        /// <returns>The validated package paths.</returns>
        private static string[] Packages(string directory, string version)
        {
            string[] expected =
            [
                "RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.WindowsBase.Canonical", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml",
                "RPF.Ribbon",
                "RPF.PresentationFramework.Aero",
                "RPF.PresentationFramework.Aero2",
                "RPF.PresentationFramework.AeroLite",
                "RPF.PresentationFramework.Classic",
                "RPF.PresentationFramework.Luna",
                "RPF.PresentationFramework.Royale",
                "RPF.UIAutomationTypes",
                "RPF.UIAutomationClient",
                "RPF.UIAutomationProvider",
                "RPF.ReachFramework",
                "RPF.System.Printing",
                "RPF.Input.Manipulations",
                "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Linux.DBus",
                "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Browser.Servo", "RPF.Sdk"
            ];
            var packages = Directory.GetFiles(directory, "*.nupkg");
            if (packages.Length != expected.Length)
            {
                throw new InvalidDataException("Release requires exactly thirty-three first-party NuGet packages.");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var package in packages)
            {
                var (id, actualVersion) = Identity(package);
                if (Array.IndexOf(expected, id) < 0 || !seen.Add(id) || !string.Equals(actualVersion, version, StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Package identity or version differs from the planned release.");
                }
            }

            Array.Sort(packages, StringComparer.Ordinal);
            return packages;
        }

        /// <summary>Reads the unique package specification identity.</summary>
        /// <param name="package">The package archive.</param>
        /// <returns>The package identifier and version.</returns>
        private static (string Id, string Version) Identity(string package)
        {
            using var archive = ZipFile.OpenRead(package);
            ZipArchiveEntry? specification = null;
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal))
                {
                    continue;
                }

                if (specification is not null)
                {
                    throw new InvalidDataException("Package must contain exactly one specification.");
                }

                specification = entry;
            }

            if (specification is null)
            {
                throw new InvalidDataException("Package specification is missing.");
            }

            using var stream = specification.Open();
            var document = XDocument.Load(stream);
            var metadata = Child(document.Root, "metadata");
            return (Child(metadata, "id").Value, Child(metadata, "version").Value);
        }

        /// <summary>Finds a unique child element without assuming a NuGet XML namespace.</summary>
        /// <param name="parent">The parent element.</param>
        /// <param name="name">The child local name.</param>
        /// <returns>The unique child.</returns>
        private static XElement Child(XElement? parent, string name)
        {
            XElement? result = null;
            foreach (var element in parent?.Elements() ?? [])
            {
                if (!string.Equals(element.Name.LocalName, name, StringComparison.Ordinal))
                {
                    continue;
                }

                if (result is not null)
                {
                    throw new InvalidDataException("Package specification contains duplicate metadata.");
                }

                result = element;
            }

            return result ?? throw new InvalidDataException("Package specification metadata is missing.");
        }

        /// <summary>Signs the packages using a private, temporary Certum session.</summary>
        /// <param name="directory">The unsigned package directory.</param>
        /// <param name="version">The planned version.</param>
        /// <returns>A task completing after signing and verification.</returns>
        private static async Task Sign(string directory, string version)
        {
            var packages = Packages(directory, version);
            var fingerprint = Fingerprint();
            _ = Required("CERTUM_EMAIL");
            _ = Required("CERTUM_OTP");
            var module = Required("SSIGN_MODULE");
            var jar = Required("JSIGN_JAR");
            if (!OperatingSystem.IsLinux() || !File.Exists(module) || !File.Exists(jar) || module.Contains('\n', StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Signing requires Linux and installed signing tools.");
            }

            var parent = Path.GetFullPath(Required("RUNNER_TEMP"));
            var session = Path.Combine(parent, $"rpf-ssign-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(session, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var priorRuntime = Environment.GetEnvironmentVariable(RuntimeDirectory);
            try
            {
                Environment.SetEnvironmentVariable(RuntimeDirectory, session);
                var configuration = Path.Combine(session, "sunpkcs11.conf");
                await File.WriteAllTextAsync(configuration, $"name = ssign\nlibrary = {module}\nslotListIndex = 0\n");
                File.SetUnixFileMode(configuration, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                foreach (var package in packages)
                {
                    await SignPayloads(package, session, jar, configuration, fingerprint);
                    await SignFile(package, jar, configuration);
                }

                await Verify(packages, fingerprint);
            }
            finally
            {
                Environment.SetEnvironmentVariable(RuntimeDirectory, priorRuntime);
                Directory.Delete(session, recursive: true);
            }
        }

        /// <summary>Checks package signatures against the configured author certificate.</summary>
        /// <param name="packages">The validated package set.</param>
        /// <param name="fingerprint">The author certificate SHA256 fingerprint.</param>
        /// <returns>A task completing after signature verification.</returns>
        private static async Task Verify(string[] packages, string fingerprint)
        {
            foreach (var package in packages)
            {
                await Run("dotnet", ["nuget", "verify", package, "--all", "--certificate-fingerprint", fingerprint]);
                await VerifyPayloads(package, fingerprint);
            }
        }

        /// <summary>Signs first-party portable executable payloads before author-signing the archive.</summary>
        /// <param name="package">The unsigned package.</param>
        /// <param name="session">The private signing directory.</param>
        /// <param name="jar">The jsign executable archive.</param>
        /// <param name="configuration">The PKCS11 configuration.</param>
        /// <param name="fingerprint">The expected Certum certificate fingerprint.</param>
        /// <returns>A task completing after payload signatures are verified and stored.</returns>
        private static async Task SignPayloads(string package, string session, string jar, string configuration, string fingerprint)
        {
            await using var archive = await ZipFile.OpenAsync(package, ZipArchiveMode.Update, CancellationToken.None);
            foreach (var entry in Payloads(archive))
            {
                var path = Path.Combine(session, $"{Guid.NewGuid():N}.dll");
                entry.ExtractToFile(path);
                var identity = AssemblyIdentity(path);
                await SignFile(path, jar, configuration);
                if (!string.Equals(identity, AssemblyIdentity(path), StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Authenticode signing changed the assembly or strong-name identity.");
                }

                await VerifyPe(path, fingerprint);
                await using (var source = File.OpenRead(path))
                await using (var destination = await entry.OpenAsync(CancellationToken.None))
                {
                    destination.SetLength(0);
                    await source.CopyToAsync(destination);
                }

                File.Delete(path);
            }
        }

        /// <summary>Verifies every first-party Authenticode payload in the author-signed archive.</summary>
        /// <param name="package">The signed package.</param>
        /// <param name="fingerprint">The expected Certum certificate fingerprint.</param>
        /// <returns>A task completing after verification and temporary cleanup.</returns>
        private static async Task VerifyPayloads(string package, string fingerprint)
        {
            var temporary = Directory.CreateTempSubdirectory("rpf-authenticode-");
            try
            {
                await using var archive = await ZipFile.OpenReadAsync(package, CancellationToken.None);
                foreach (var entry in Payloads(archive))
                {
                    var path = Path.Combine(temporary.FullName, $"{Guid.NewGuid():N}.dll");
                    entry.ExtractToFile(path);
                    await VerifyPe(path, fingerprint);
                    File.Delete(path);
                }
            }
            finally
            {
                temporary.Delete(recursive: true);
            }
        }

        /// <summary>Finds the owned managed and Windows native portable executables.</summary>
        /// <param name="archive">The package archive.</param>
        /// <returns>The selected first-party payloads.</returns>
        private static List<ZipArchiveEntry> Payloads(ZipArchive archive)
        {
            var result = new List<ZipArchiveEntry>();
            foreach (var entry in archive.Entries)
            {
                if (OwnedPayload(entry.FullName))
                {
                    result.Add(entry);
                }
            }

            if (result.Count == 0)
            {
                throw new InvalidDataException("First-party package contains no expected executable payload.");
            }

            return result;
        }

        /// <summary>Identifies RPF-managed DLLs and first-party Windows Rust libraries.</summary>
        /// <param name="path">The archive entry path.</param>
        /// <returns>Whether the payload belongs to this release.</returns>
        private static bool OwnedPayload(string path)
        {
            if (!path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var name = Path.GetFileName(path);
            if (path.StartsWith("runtimes/win-", StringComparison.Ordinal))
            {
                return OwnedNativePayload(name);
            }

            var managed = path.StartsWith("lib/", StringComparison.Ordinal) || path.StartsWith("tools/", StringComparison.Ordinal);
            return managed && IsCanonicalManagedPayload(name);
        }

        /// <summary>Checks the RPF prefix and canonical managed library filenames.</summary>
        /// <param name="name">The managed library filename.</param>
        /// <returns>Whether the managed payload belongs to this release.</returns>
        private static bool IsCanonicalManagedPayload(string name) => name.StartsWith("RPF.", StringComparison.Ordinal) ||
            name.Equals("WindowsBase.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationCore.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationFramework.dll", StringComparison.Ordinal) ||
            IsCanonicalThemePayload(name) || IsCanonicalContractPayload(name);

        /// <summary>Checks the exact admitted theme library filenames.</summary>
        /// <param name="name">The managed library filename.</param>
        /// <returns>Whether the payload is an admitted theme library.</returns>
        private static bool IsCanonicalThemePayload(string name) =>
            name.Equals("PresentationFramework.Aero.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationFramework.Aero2.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationFramework.AeroLite.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationFramework.Classic.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationFramework.Luna.dll", StringComparison.Ordinal) ||
            name.Equals("PresentationFramework.Royale.dll", StringComparison.Ordinal);

        /// <summary>Checks the remaining canonical contract library filenames.</summary>
        /// <param name="name">The managed library filename.</param>
        /// <returns>Whether the payload is an admitted contract library.</returns>
        private static bool IsCanonicalContractPayload(string name) =>
            name.Equals("System.Xaml.dll", StringComparison.Ordinal) ||
            name.Equals("System.Windows.Controls.Ribbon.dll", StringComparison.Ordinal) ||
            name.Equals("System.Windows.Input.Manipulations.dll", StringComparison.Ordinal) ||
            name.Equals("UIAutomationTypes.dll", StringComparison.Ordinal) ||
            name.Equals("UIAutomationClient.dll", StringComparison.Ordinal) ||
            name.Equals("UIAutomationProvider.dll", StringComparison.Ordinal) ||
            name.Equals("ReachFramework.dll", StringComparison.Ordinal) ||
            name.Equals("System.Printing.dll", StringComparison.Ordinal);

        /// <summary>Checks the explicit first-party Windows native library list.</summary>
        /// <param name="name">The native library filename.</param>
        /// <returns>Whether Authenticode signing is required.</returns>
        private static bool OwnedNativePayload(string name) => name is "rpf_native.dll" or "rpf_window.dll" or "rpf_servo.dll";

        /// <summary>Captures metadata identity and strong-name bytes before Authenticode changes.</summary>
        /// <param name="path">The portable executable.</param>
        /// <returns>The unchanged managed identity, or an empty string for native libraries.</returns>
        private static string AssemblyIdentity(string path)
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            if (!pe.HasMetadata)
            {
                return string.Empty;
            }

            var reader = pe.GetMetadataReader();
            var assembly = reader.GetAssemblyDefinition();
            var module = reader.GetModuleDefinition();
            var signatureDirectory = pe.PEHeaders.CorHeader?.StrongNameSignatureDirectory ?? default;
            var signature = signatureDirectory.Size == 0
                ? string.Empty
                : Convert.ToHexString(pe.GetSectionData(signatureDirectory.RelativeVirtualAddress).GetContent(0, signatureDirectory.Size).AsSpan());
            return $"{reader.GetString(assembly.Name)}|{assembly.Version}|{reader.GetGuid(module.Mvid)}|{Convert.ToHexString(reader.GetBlobBytes(assembly.PublicKey))}|{signature}";
        }

        /// <summary>Signs a PE or NuGet file using the same private remote session.</summary>
        /// <param name="path">The executable or package.</param>
        /// <param name="jar">The jsign executable archive.</param>
        /// <param name="configuration">The PKCS11 configuration.</param>
        /// <returns>A task completing when jsign succeeds.</returns>
        private static async Task SignFile(string path, string jar, string configuration)
        {
            await Run(
                "java",
                ["-jar", jar, "--storetype", "PKCS11", "--keystore", configuration, "--storepass", string.Empty,
                "--alg", "SHA-256", "--tsmode", "RFC3161", "--tsaurl", "http://time.certum.pl", "--replace", path]);
        }

        /// <summary>Checks Authenticode content, trust, timestamp, and signer fingerprint.</summary>
        /// <param name="path">The signed portable executable.</param>
        /// <param name="fingerprint">The expected SHA256 leaf certificate fingerprint.</param>
        /// <returns>A task completing when osslsigncode verification succeeds.</returns>
        private static async Task VerifyPe(string path, string fingerprint)
        {
            await Run("osslsigncode", ["verify", "-in", path, "-require-leaf-hash", $"sha256:{fingerprint}"]);
        }

        /// <summary>Verifies the complete signed set before uploading any package.</summary>
        /// <param name="directory">The signed package directory.</param>
        /// <param name="version">The planned version.</param>
        /// <returns>A task completing after package publication.</returns>
        private static async Task Publish(string directory, string version)
        {
            var packages = Packages(directory, version);
            await Verify(packages, Fingerprint());
            var key = Required("NUGET_API_KEY");
            foreach (var package in packages)
            {
                await Run("dotnet", ["nuget", "push", package, "--source", "https://api.nuget.org/v3/index.json", "--api-key", key, "--skip-duplicate"]);
            }
        }

        /// <summary>Creates the release tag and attaches the verified packages.</summary>
        /// <param name="directory">The signed package directory.</param>
        /// <param name="version">The planned version.</param>
        /// <param name="sha">The verified source commit.</param>
        /// <param name="prerelease">Whether this is a prerelease.</param>
        /// <returns>A task completing after release creation.</returns>
        private static async Task CreateRelease(string directory, string version, string sha, string prerelease)
        {
            var packages = Packages(directory, version);
            await Verify(packages, Fingerprint());
            var resolved = (await Run("git", ["rev-parse", "HEAD"])).Trim();
            if (!string.Equals(resolved, sha, StringComparison.Ordinal) || !bool.TryParse(prerelease, out var isPrerelease))
            {
                throw new InvalidOperationException("Release must target the verified source SHA and valid prerelease flag.");
            }

            var existingTag = await Run("git", ["ls-remote", "--tags", "origin", $"refs/tags/v{version}"]);
            if (!string.IsNullOrWhiteSpace(existingTag))
            {
                throw new InvalidOperationException("Release tag already exists remotely; inspect its target and release before retrying.");
            }

            var arguments = new List<string> { "release", "create", $"v{version}", "--target", sha, "--title", $"v{version}", "--generate-notes" };
            if (isPrerelease)
            {
                arguments.Add("--prerelease");
            }

            arguments.AddRange(packages);
            await Run("gh", arguments);
        }

        /// <summary>Reads and validates the signer SHA256 certificate fingerprint.</summary>
        /// <returns>The normalized certificate fingerprint.</returns>
        private static string Fingerprint()
        {
            var value = new System.Text.StringBuilder(FingerprintLength);
            foreach (var character in Required("CERTUM_CERT_FINGERPRINT"))
            {
                if (char.IsWhiteSpace(character) || character == ':')
                {
                    continue;
                }

                if (!Uri.IsHexDigit(character))
                {
                    throw new InvalidOperationException("CERTUM_CERT_FINGERPRINT must be a SHA256 certificate fingerprint.");
                }

                _ = value.Append(character);
            }

            if (value.Length != FingerprintLength)
            {
                throw new InvalidOperationException("CERTUM_CERT_FINGERPRINT must be a SHA256 certificate fingerprint.");
            }

            return value.ToString();
        }

        /// <summary>Reads a required environment variable without exposing its value.</summary>
        /// <param name="name">The variable name.</param>
        /// <returns>The nonempty value.</returns>
        private static string Required(string name)
        {
            return Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : throw new InvalidOperationException($"Required environment variable {name} is missing.");
        }

        /// <summary>Removes credential values from diagnostic output.</summary>
        /// <param name="value">The diagnostic text.</param>
        /// <returns>The redacted text.</returns>
        private static string Redact(string value)
        {
            foreach (var variable in new[] { "CERTUM_EMAIL", "CERTUM_OTP", "CERTUM_CERT_FINGERPRINT", "NUGET_API_KEY", "GH_TOKEN" })
            {
                var secret = Environment.GetEnvironmentVariable(variable);
                if (!string.IsNullOrEmpty(secret))
                {
                    value = value.Replace(secret, "***", StringComparison.Ordinal);
                }
            }

            return value;
        }

        /// <summary>Runs one tool with individual arguments, without shell expansion.</summary>
        /// <param name="file">The executable name.</param>
        /// <param name="arguments">The individual arguments.</param>
        /// <returns>The standard output after successful execution.</returns>
        private static async Task<string> Run(string file, IEnumerable<string> arguments)
        {
            var start = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException($"Failed to start {file}.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync();
            if (status.Canceled || status.Signal is not null)
            {
                throw new InvalidOperationException($"{file} did not exit normally: {status.Signal}.");
            }

            var exitCode = status.ExitCode;
#else
            await process.WaitForExitAsync();
            var exitCode = process.ExitCode;
#endif
            var result = await output;
            var errors = await error;
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"{file} exited with code {exitCode}: {Redact(errors)} {Redact(result)}");
            }

            return result;
        }
    }
}

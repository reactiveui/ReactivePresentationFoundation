// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Provides noninteractive per-fixture SSH signing, independent of user signing configuration.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Per-fixture signing directory.</summary>
    private const string FixtureSigningDirectory = "fixture-signing";

    /// <summary>Private fixture SSH key.</summary>
    private const string FixtureSigningKey = "key";

    /// <summary>Fixture signing principal.</summary>
    private const string FixturePrincipal = "agentwork@example.invalid";

    /// <summary>Fixture trusted signer file.</summary>
    private const string FixtureAllowedSigners = "allowed-signers";

    /// <summary>Resolves the platform's SSH signing executable.</summary>
    /// <returns>The SSH key generator and signer executable.</returns>
    private static string SigningExecutable() => OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "OpenSSH", "ssh-keygen.exe")
        : "ssh-keygen";

    /// <summary>Generates an unencrypted disposable key without prompting or consulting an agent.</summary>
    /// <param name="root">The generated fixture directory.</param>
    private static void CreateFixtureSigner(string root)
    {
        var directory = Path.Combine(root, FixtureSigningDirectory);
        _ = Directory.CreateDirectory(directory);
        var key = Path.Combine(directory, FixtureSigningKey);
        var start = new ProcessStartInfo(SigningExecutable())
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in (string[])["-q", "-t", "ed25519", "-N", string.Empty, "-C", FixturePrincipal, "-f", key])
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start fixture signing key generation.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        if (Exit(process) != 0)
        {
            throw new InvalidOperationException(output + error);
        }

        File.WriteAllText(
            Path.Combine(directory, FixtureAllowedSigners),
            $"{FixturePrincipal} {File.ReadAllText($"{key}.pub")}");
    }

    /// <summary>Applies private fixture signing configuration to every Git process.</summary>
    /// <param name="start">The isolated Git process.</param>
    /// <param name="root">The current generated checkout or bare remote.</param>
    private static void ConfigureFixtureSigning(ProcessStartInfo start, string root)
    {
        foreach (var value in FixtureSigningConfiguration(root))
        {
            start.ArgumentList.Add("-c");
            start.ArgumentList.Add(value);
        }
    }

    /// <summary>Persists fixture trust so the production tool can independently verify signatures.</summary>
    /// <param name="root">The generated checkout.</param>
    private static void ConfigureFixtureRepository(string root)
    {
        foreach (var value in FixtureSigningConfiguration(root))
        {
            var separator = value.IndexOf('=');
            _ = Git(root, "config", "--local", value[..separator], value[(separator + 1)..]);
        }
    }

    /// <summary>Builds independent signing and trust configuration for one fixture.</summary>
    /// <param name="root">The generated checkout.</param>
    /// <returns>The explicit Git configuration values.</returns>
    private static string[] FixtureSigningConfiguration(string root)
    {
        var current = new DirectoryInfo(root);
        while (current is not null && !Directory.Exists(Path.Combine(current.FullName, FixtureSigningDirectory)))
        {
            current = current.Parent;
        }

        var directory = current is null
            ? throw new DirectoryNotFoundException("Cannot find fixture signing identity.")
            : Path.Combine(current.FullName, FixtureSigningDirectory);
        return
        [
            "gpg.format=ssh",
            $"gpg.ssh.program={GitSigningPath(SigningExecutable())}",
            $"gpg.ssh.allowedSignersFile={GitSigningPath(Path.Combine(directory, FixtureAllowedSigners))}",
            $"user.signingkey={GitSigningPath(Path.Combine(directory, FixtureSigningKey))}",
            $"user.email={FixturePrincipal}",
            "commit.gpgsign=true",
            "core.autocrlf=false",
            "user.name=AgentWorkTests",
        ];
    }

    /// <summary>Uses paths understood consistently by Git's SSH subprocess launcher.</summary>
    /// <param name="path">The native fixture path.</param>
    /// <returns>The portable Git path.</returns>
    private static string GitSigningPath(string path) => path.Replace('\\', '/');
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks conservative Linux process launch reconstruction.</summary>
public sealed class GtkApplicationLaunchPrefixTests
{
    /// <summary>An option-shaped application argument.</summary>
    private const string PrivateArgument = "--private";

    /// <summary>An absolute host runtime configuration.</summary>
    private const string RuntimeConfigPath = "/app/runtime.json";

    /// <summary>A host runtime version option.</summary>
    private const string FxVersionOption = "--fx-version";

    /// <summary>A runtime version.</summary>
    private const string RuntimeVersion = "10.0.0";

    /// <summary>A relative assembly operand.</summary>
    private const string RelativeAssembly = "a.dll";

    /// <summary>An unknown host executable name.</summary>
    private const string CustomHost = "custom";

    /// <summary>An unknown host executable path.</summary>
    private const string CustomHostPath = "/app/custom";

    /// <summary>The host program name.</summary>
    private const string DotNet = "dotnet";

    /// <summary>An application argument that must not be recorded.</summary>
    private const string Secret = "secret";

    /// <summary>A Unicode entry assembly.</summary>
    private const string UnicodeAssembly = "/app/日本語.dll";

    /// <summary>The absolute host executable.</summary>
    private const string DotNetPath = "/usr/bin/dotnet";

    /// <summary>A host runtime configuration option.</summary>
    private const string RuntimeConfigOption = "--runtimeconfig";

    /// <summary>A managed entry assembly.</summary>
    private const string AssemblyPath = "/app/a.dll";

    /// <summary>A native apphost path.</summary>
    private const string AppHostPath = "/app/apphost";

    /// <summary>An executable application path.</summary>
    private const string AppPath = "/app/app";

    /// <summary>An apphost named dotnet is still an apphost and its arguments are removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApphostNamedDotnetDoesNotLeakArguments()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(Bytes(DotNet, Secret, string.Empty), ["/app/dotnet.dll", Secret, string.Empty], "/app/dotnet", out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, ["/app/dotnet"]);
    }

    /// <summary>The host and assembly are retained while app arguments are removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HostedAssemblyRetainsOnlyLaunchPrefix()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(Bytes(DotNet, UnicodeAssembly, Secret, PrivateArgument), [UnicodeAssembly, Secret, PrivateArgument], DotNetPath, out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [DotNetPath, UnicodeAssembly]);
    }

    /// <summary>Recognized exec options retain their absolute operands.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecOptionsAreRetained()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(
            Bytes(DotNet, "exec", RuntimeConfigOption, RuntimeConfigPath, FxVersionOption, RuntimeVersion, AssemblyPath, Secret),
            [AssemblyPath, Secret],
            DotNetPath,
            out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [DotNetPath, "exec", RuntimeConfigOption, RuntimeConfigPath, FxVersionOption, RuntimeVersion, AssemblyPath]);
    }

    /// <summary>A relative entry is replaced by its runtime-resolved path for replay from any directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeEntryUsesManagedAbsolutePath()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(
            Bytes(DotNet, "./app/a.dll", Secret, PrivateArgument),
            [AssemblyPath, Secret, PrivateArgument],
            DotNetPath,
            out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [DotNetPath, AssemblyPath]);

        success = GtkApplicationLaunchPrefix.TryCreate(Bytes(DotNet, RelativeAssembly), [AssemblyPath], DotNetPath, out prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [DotNetPath, AssemblyPath]);

        success = GtkApplicationLaunchPrefix.TryCreate(
            Bytes(DotNet, RelativeAssembly, string.Empty, Secret, Secret, RuntimeConfigOption),
            [AssemblyPath, string.Empty, Secret, Secret, RuntimeConfigOption],
            DotNetPath,
            out prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [DotNetPath, AssemblyPath]);
    }

    /// <summary>Relative entries retain recognized host options without retaining application arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeExecEntryRetainsOptionsOnly()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(
            Bytes(DotNet, "exec", RuntimeConfigOption, RuntimeConfigPath, FxVersionOption, RuntimeVersion, "app/a.dll", Secret),
            [AssemblyPath, Secret],
            DotNetPath,
            out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [DotNetPath, "exec", RuntimeConfigOption, RuntimeConfigPath, FxVersionOption, RuntimeVersion, AssemblyPath]);
    }

    /// <summary>Zero application arguments require no special suffix marker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoApplicationArgumentsAreAccepted()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(Bytes("relative-apphost"), [AppHostPath], AppHostPath, out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [AppHostPath]);
    }

    /// <summary>A normal framework-dependent apphost reports its adjacent entry DLL.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagedApphostUsesItsAdjacentAssembly()
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(Bytes("app", Secret), ["/app/app.dll", Secret], AppPath, out var prefix);
        await Assert.That(success).IsTrue();
        await AssertPrefix(prefix, [AppPath]);
    }

    /// <summary>A relative Native AOT entry is replayed using the absolute executable path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeNativeEntryUsesAbsoluteExecutable()
    {
        foreach (var relative in new[] { "app", "./app", "app/app", "./app/app" })
        {
            var success = GtkApplicationLaunchPrefix.TryCreate(
                Bytes(relative, Secret, string.Empty, Secret, PrivateArgument),
                [relative, Secret, string.Empty, Secret, PrivateArgument],
                AppPath,
                out var prefix);
            await Assert.That(success).IsTrue();
            await AssertPrefix(prefix, [AppPath]);
        }

        var unicode = GtkApplicationLaunchPrefix.TryCreate(Bytes("./日本 語"), ["./日本 語"], "/app/日本 語", out var unicodePrefix);
        await Assert.That(unicode).IsTrue();
        await AssertPrefix(unicodePrefix, ["/app/日本 語"]);
    }

    /// <summary>Malformed or unavailable proc snapshots never yield a prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MalformedSnapshotsFailClosed()
    {
        await AssertFailure([], [AppPath], AppPath);
        await AssertFailure([0xff, 0], [AppPath], AppPath);
        await AssertFailure("app"u8.ToArray(), [AppPath], AppPath);
        await AssertFailure(new byte[GtkApplicationLaunchPrefix.MaximumCommandLineBytes + 1], [AppPath], AppPath);
        await AssertFailure(Bytes("app"), [], AppPath);
        await AssertFailure(Bytes("app"), [AppPath], null);
    }

    /// <summary>Ambiguous and relative host details never produce a replay command.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AmbiguousAndMismatchedInputsFailClosed()
    {
        await AssertFailure(Bytes("app", Secret), [AppPath, "different"], AppPath);
        await AssertFailure(Bytes("app", "extra", Secret), [AppPath, Secret], AppPath);
        await AssertFailure(Bytes(CustomHost, AssemblyPath), [AssemblyPath], CustomHostPath);
        await AssertFailure(Bytes(DotNet, "other/a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, RelativeAssembly, Secret), [AssemblyPath, "different"], DotNetPath);
        await AssertFailure(Bytes(DotNet, "pp/a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, "../app/a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, "app/../app/a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, "app/./a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, "app//a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, "././app/a.dll"), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(CustomHost, "app/a.dll"), [AssemblyPath], CustomHostPath);
        await AssertFailure(Bytes(DotNet, "exec", RuntimeConfigOption, "runtime.json", AssemblyPath), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, "exec", "--unknown", Secret, AssemblyPath), [AssemblyPath], DotNetPath);
        await AssertFailure(Bytes(DotNet, AssemblyPath), [AssemblyPath], DotNet);
        await AssertFailure(Bytes(CustomHost), [AssemblyPath], CustomHostPath);
        await AssertFailure(Bytes("app"), ["/app/app.dll"], "/app/\ud800");
        await AssertFailure(Bytes("app"), [CustomHost], AppPath);
        await AssertFailure(Bytes(CustomHost), [CustomHost], AppPath);
        await AssertFailure(Bytes("../app/app"), ["../app/app"], AppPath);
        await AssertFailure(Bytes("app//app"), ["app//app"], AppPath);
        await AssertFailure(Bytes(DotNet, RelativeAssembly), [RelativeAssembly], DotNetPath);
    }

    /// <summary>Converts exact proc argument elements to bytes.</summary>
    /// <param name="arguments">The argument elements.</param>
    /// <returns>The terminated UTF-8 bytes.</returns>
    private static byte[] Bytes(params string[] arguments) => Encoding.UTF8.GetBytes(string.Join('\0', arguments) + '\0');

    /// <summary>Compares each prefix element without reflection.</summary>
    /// <param name="actual">The generated prefix.</param>
    /// <param name="expected">The expected prefix.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertPrefix(string[] actual, string[] expected)
    {
        await Assert.That(actual.Length).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(actual[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Asserts that a failed parse returns no partial prefix.</summary>
    /// <param name="bytes">The proc snapshot.</param>
    /// <param name="managed">The managed argument snapshot.</param>
    /// <param name="processPath">The executable path.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailure(byte[] bytes, string[] managed, string? processPath)
    {
        var success = GtkApplicationLaunchPrefix.TryCreate(bytes, managed, processPath, out var prefix);
        await Assert.That(success).IsFalse();
        await Assert.That(prefix).IsEmpty();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks recent-item command construction through the native launcher.</summary>
public sealed partial class GtkRecentLaunchTests
{
    /// <summary>The legacy program-name fallback.</summary>
    private const string Fallback = "fallback";

    /// <summary>The isolated display initialization failure.</summary>
    private const string DisplayFailure = "GTK could not initialize the isolated display.";

    /// <summary>The alternate supplied file URI.</summary>
    private const string OtherFileUri = "file:///tmp/other%20folder";

    /// <summary>The local path represented by the alternate supplied file URI.</summary>
    private const string OtherFilePath = "/tmp/other folder";

    /// <summary>Checks shell forwarding of an escaped item to one executable through both GIO launch modes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShellWrappedLiteralPreservesEscapedItemThroughGio()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const string uri = "file:///tmp/rpf%20space%25u%27%22%24%60%E6%97%A5";
        using var harness = new RecentLaunchHarness(true);
        var command = GtkRecentLaunchCommand.Create(
            ["/bin/sh", "-c", "if [ \"$#\" -gt 2 ]; then exec \"$1\" \"$3\"; else exec \"$1\" \"$2\"; fi", "rpf", harness.ScriptPath],
            uri,
            GtkRecentLaunchSuffixMode.Literal);
        var noFile = harness.Launch(command, uri);
        var withFile = harness.Launch(command, uri, passFile: true);
        await Assert.That(noFile.Arguments.Length).IsEqualTo(1);
        await Assert.That(noFile.Arguments[0]).IsEqualTo(uri);
        await Assert.That(withFile.Arguments.Length).IsEqualTo(1);
        await Assert.That(withFile.Arguments[0]).IsEqualTo("/tmp/rpf space%u'\"$`日");
    }

    /// <summary>Shows that GTK's direct command consumer does not perform GIO's second percent expansion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShellWrappedLiteralDirectCommandRetainsEscapedPercents()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const string uri = "file:///tmp/rpf%20space%25u";
        using var harness = new RecentLaunchHarness();
        var command = GtkRecentLaunchCommand.Create(
            ["/bin/sh", "-c", "exec \"$1\" \"$2\"", "rpf", harness.ScriptPath],
            uri,
            GtkRecentLaunchSuffixMode.Literal);
        var result = harness.Launch(command, uri, direct: true);
        await Assert.That(result.Arguments.Length).IsEqualTo(1);
        await Assert.That(result.Arguments[0]).IsEqualTo("file:///tmp/rpf%%20space%%25u");
    }

    /// <summary>Preserves an escaped item and adversarial fixed arguments across GTK and GIO consumers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedItemCommandPreservesArgumentsAcrossConsumers()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const string uri = "file:///tmp/rpf%20space%25u%27%22%24%60%E6%97%A5";
        var sentinel = Path.Combine(Path.GetTempPath(), $"rpf-recent-injection-{Guid.NewGuid():N}");
        var argument = $"literal %u ' \" \\ $(touch {sentinel}) 日";
        using var harness = new RecentLaunchHarness(true);
        var command = GtkRecentLaunchCommand.ForBookmarkItem(Fallback, [harness.ScriptPath, argument, string.Empty], uri);
        var direct = harness.Launch(command, uri, direct: true);
        var noFile = harness.Launch(command, uri);
        var withFile = harness.Launch(command, uri, passFile: true);
        var otherFile = harness.Launch(command, uri, passFile: true, suppliedUri: OtherFileUri);
        const int expectedCount = 3;
        foreach (var result in new[] { direct.Arguments, noFile.Arguments, withFile.Arguments, otherFile.Arguments })
        {
            await Assert.That(result.Length).IsEqualTo(expectedCount);
            await Assert.That(result[0]).IsEqualTo(argument);
            await Assert.That(result[1]).IsEqualTo(string.Empty);
        }

        await Assert.That(direct.Arguments[2]).IsEqualTo(uri);
        await Assert.That(noFile.Arguments[2]).IsEqualTo(uri);
        await Assert.That(withFile.Arguments[2]).IsEqualTo("/tmp/rpf space%u'\"$`日");
        await Assert.That(otherFile.Arguments[2]).IsEqualTo(OtherFilePath);
        await Assert.That(File.Exists(sentinel)).IsFalse();
        var fallback = GtkRecentLaunchCommand.ForBookmarkItem(harness.ScriptPath, ["/invalid", "bad\nargument"], uri);
        var fallbackResult = harness.Launch(fallback, uri, direct: true);
        await Assert.That(fallbackResult.Arguments.Length).IsEqualTo(1);
        await Assert.That(fallbackResult.Arguments[0]).IsEqualTo(uri);
    }

    /// <summary>Retains ordinary commands and encodes large per-item scripts.</summary>
    /// <param name="character">The character used to build a large argument.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments('x', 530_000)]
    [Arguments('日', 180_000)]
    public async Task EncodedItemUsesChunkedCommandForLargeInputs(char character, int length)
    {
        string[] prefix = ["/app", "fixed"];
        string[] oversized = ["/app", new string(character, length)];
        await Assert.That(GtkRecentLaunchCommand.ForBookmarkItem(Fallback, prefix, "file:///tmp/plain"))
            .IsEqualTo(GtkRecentLaunchCommand.ForBookmark(Fallback, prefix));
        await Assert.That(GtkRecentLaunchCommand.ForBookmarkItem(Fallback, oversized, "file:///tmp/space%20name"))
            .StartsWith("\"/bin/sh\"");
    }

    /// <summary>Reassembles oversized scripts without changing arguments or escaped folder URIs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChunkedItemPreservesArgumentsAcrossConsumers()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const int Repetitions = 60_000;
        const int ExpectedCount = 3;
        const string Uri = "file:///tmp/chunked%20folder%25u";
        string sentinel = Path.Combine(Path.GetTempPath(), $"rpf-chunked-injection-{Guid.NewGuid():N}");
        string argument = $"{new string('%', Repetitions)} ' \\\" $(touch {sentinel}) 😀";
        using var harness = new RecentLaunchHarness(true);
        var command = GtkRecentLaunchCommand.ForBookmarkItem(Fallback, [harness.ScriptPath, argument, string.Empty], Uri);
        var direct = harness.Launch(command, Uri, direct: true);
        var gio = harness.Launch(command, Uri);
        var withFile = harness.Launch(command, Uri, passFile: true);
        var otherFile = harness.Launch(command, Uri, passFile: true, suppliedUri: OtherFileUri);
        foreach (var result in new[] { direct.Arguments, gio.Arguments, withFile.Arguments, otherFile.Arguments })
        {
            await Assert.That(result.Length).IsEqualTo(ExpectedCount);
            await Assert.That(result[0]).IsEqualTo(argument);
            await Assert.That(result[1]).IsEqualTo(string.Empty);
        }

        await Assert.That(direct.Arguments[2]).IsEqualTo(Uri);
        await Assert.That(gio.Arguments[2]).IsEqualTo(Uri);
        await Assert.That(withFile.Arguments[2]).IsEqualTo("/tmp/chunked folder%u");
        await Assert.That(otherFile.Arguments[2]).IsEqualTo(OtherFilePath);
        await Assert.That(File.Exists(sentinel)).IsFalse();
    }

    /// <summary>Preserves a launchable multi-argument command beyond the encoded-script cutoff.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LargeChunkedItemPreservesArgumentsAcrossConsumers()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const int ArgumentCount = 8;
        const int ArgumentLength = 20_000;
        const string Uri = "file:///tmp/large%20folder%25u";
        var argument = new string('%', ArgumentLength);
        using var harness = new RecentLaunchHarness();
        var prefix = new string[ArgumentCount + 1];
        prefix[0] = harness.ScriptPath;
        Array.Fill(prefix, argument, 1, ArgumentCount);
        var command = GtkRecentLaunchCommand.ForBookmarkItem(Fallback, prefix, Uri);
        var direct = harness.Launch(command, Uri, direct: true);
        var gio = harness.Launch(command, Uri);
        var withFile = harness.Launch(command, Uri, passFile: true);
        var otherFile = harness.Launch(command, Uri, passFile: true, suppliedUri: OtherFileUri);
        foreach (var result in new[] { direct.Arguments, gio.Arguments, withFile.Arguments, otherFile.Arguments })
        {
            await Assert.That(result.Length).IsEqualTo(ArgumentCount + 1);
            for (var index = 0; index < ArgumentCount; index++)
            {
                await Assert.That(result[index]).IsEqualTo(argument);
            }
        }

        await Assert.That(direct.Arguments[ArgumentCount]).IsEqualTo(Uri);
        await Assert.That(gio.Arguments[ArgumentCount]).IsEqualTo(Uri);
        await Assert.That(withFile.Arguments[ArgumentCount]).IsEqualTo("/tmp/large folder%u");
        await Assert.That(otherFile.Arguments[ArgumentCount]).IsEqualTo(OtherFilePath);
    }

    /// <summary>Accepts supplementary characters across possible script-chunk boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChunkedItemKeepsSupplementaryCharactersTogether()
    {
        const int ChunkCharacters = 8192;
        const string Uri = "file:///tmp/space%20name";
        const string ScriptPrefix = "if [ \"$#\" -gt 0 ]; then item=$1; else item=$(printf 'file\\072///tmp/space\\04520name'); fi; exec \"$(printf '/app')\" \"$(printf '";
        const int ChunkCount = 10;
        var baseLength = (ChunkCount * ChunkCharacters) - 1 - ScriptPrefix.Length;
        const int Variations = 3;
        bool allChunked = true;
        for (var index = 0; index < Variations; index++)
        {
            string argument = $"{new string('x', baseLength + index - 1)}😀";
            string command = GtkRecentLaunchCommand.ForBookmarkItem(Fallback, ["/app", argument], Uri);
            allChunked &= command.StartsWith("\"/bin/sh\"", StringComparison.Ordinal);
        }

        await Assert.That(allChunked).IsTrue();
    }

    /// <summary>Preserves a long ordinary argument and an escaped folder URI through the native launchers.</summary>
    /// <param name="character">The character used to build the argument.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments('x')]
    [Arguments('日')]
    public async Task EncodedItemPreservesLongArgumentsAcrossConsumers(char character)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const int ArgumentLength = 20_000;
        const int ExpectedCount = 2;
        const string Uri = "file:///tmp/long%20folder%25u";
        string argument = $"-n{new string(character, ArgumentLength)}😀";
        using var harness = new RecentLaunchHarness(true);
        var command = GtkRecentLaunchCommand.ForBookmarkItem(Fallback, [harness.ScriptPath, argument], Uri);
        var direct = harness.Launch(command, Uri, direct: true);
        var gio = harness.Launch(command, Uri);
        var withFile = harness.Launch(command, Uri, passFile: true);
        foreach (var result in new[] { direct.Arguments, gio.Arguments, withFile.Arguments })
        {
            await Assert.That(result.Length).IsEqualTo(ExpectedCount);
            await Assert.That(result[0]).IsEqualTo(argument);
        }

        await Assert.That(direct.Arguments[1]).IsEqualTo(Uri);
        await Assert.That(gio.Arguments[1]).IsEqualTo(Uri);
        await Assert.That(withFile.Arguments[1]).IsEqualTo("/tmp/long folder%u");
    }

    /// <summary>Preserves the selected expansion stage and quotes literal arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentCommandEncodesLiteralsAndSelectsExpansionStage()
    {
        string[] prefix = ["app space", "quote\"'\\$`%u", string.Empty];
        const string EncodedPrefix = "\"app space\" \"quote\\\"'\\\\\\$\\`%%%%u\" \"\" ";

        await Assert.That(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.Literal)).IsEqualTo($"{EncodedPrefix}\"%%%%u\"");
        await Assert.That(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.BookmarkPlaceholder)).IsEqualTo($"{EncodedPrefix}%u");
        await Assert.That(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.DeferredPlaceholder)).IsEqualTo($"{EncodedPrefix}%%u");
        await Assert.That(GtkRecentLaunchCommand.ForBookmark(Fallback, null)).IsEqualTo($"\"{Fallback}\" %u");
        await Assert.That(GtkRecentLaunchCommand.ForBookmark(Fallback, prefix)).IsEqualTo($"{EncodedPrefix}%u");
    }

    /// <summary>Rejects XML-invalid, normalized and malformed arguments before storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentCommandRejectsUnrepresentableArguments()
    {
        foreach (var value in new[] { "\0", "\u0001", "\t", "\n", "\r", "\u001f", "\ufffe", "\uffff", "\ud800", "\udc00", "\ud800x" })
        {
            await Assert.That(GtkRecentLaunchCommand.IsBookmarkSafe(value)).IsFalse();
            await Assert.That(() => GtkRecentLaunchCommand.Create(["/app", value], "%u", GtkRecentLaunchSuffixMode.BookmarkPlaceholder)).Throws<ArgumentException>();
            await Assert.That(() => GtkRecentLaunchCommand.Create(["/app"], value, GtkRecentLaunchSuffixMode.Literal)).Throws<ArgumentException>();
            await Assert.That(() => GtkRecentLaunchCommand.ForBookmark(value, null)).Throws<ArgumentException>();
            await Assert.That(GtkRecentLaunchCommand.ForBookmark(Fallback, ["/app", value])).IsEqualTo($"\"{Fallback}\" %u");
        }

        await Assert.That(GtkRecentLaunchCommand.IsBookmarkSafe("\u007f\u0085\u009f\u00e9\U0001f600")).IsTrue();
    }

    /// <summary>Uses a safe application name or avoids unrepresentable metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentApplicationNameUsesSafeFallback()
    {
        await Assert.That(GtkRecentLaunchCommand.SelectApplicationName("name", Fallback)).IsEqualTo("name");
        await Assert.That(GtkRecentLaunchCommand.SelectApplicationName("bad\nname", Fallback)).IsEqualTo(Fallback);
        await Assert.That(GtkRecentLaunchCommand.SelectApplicationName(null, Fallback)).IsEqualTo(Fallback);
        await Assert.That(GtkRecentLaunchCommand.SelectApplicationName("bad\nname", "bad\tprogram")).IsNull();
    }

    /// <summary>Characterizes launchers that provide a file as well as the stored command.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiteralRecentCommandWithSuppliedFile()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const string uri = "file:///tmp/rpf%20space%25u";
        const int expectedArguments = 2;
        using var harness = new RecentLaunchHarness();
        var command = GtkRecentLaunchCommand.Create([harness.ScriptPath], uri, GtkRecentLaunchSuffixMode.Literal);
        var result = harness.Launch(command, uri, passFile: true);

        await Assert.That(result.Arguments.Length).IsEqualTo(expectedArguments);
        await Assert.That(result.Arguments[0]).IsEqualTo(uri);
        await Assert.That(result.Arguments[1]).IsEqualTo("/tmp/rpf space%u");
    }

    /// <summary>Distinguishes an absent file argument from one intentionally empty argument.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredRecentCommandRequiresSuppliedFile()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const string uri = "file:///tmp/rpf%20space%25u";
        const int pairLength = 2;
        const int mixedLength = 3;
        using var harness = new RecentLaunchHarness();
        var directNone = harness.CaptureDirectly();
        var directEmpty = harness.CaptureDirectly(string.Empty);
        var directPair = harness.CaptureDirectly(string.Empty, string.Empty);
        var directMixed = harness.CaptureDirectly("x", string.Empty, "y");
        var deferred = GtkRecentLaunchCommand.Create([harness.ScriptPath], "%u", GtkRecentLaunchSuffixMode.DeferredPlaceholder);
        var empty = GtkRecentLaunchCommand.Create([harness.ScriptPath], string.Empty, GtkRecentLaunchSuffixMode.Literal);
        var noFile = harness.Launch(deferred, uri);
        var withFile = harness.Launch(deferred, uri, passFile: true);
        var emptyArgument = harness.Launch(empty, uri);

        await Assert.That(directNone.Length).IsEqualTo(0);
        await Assert.That(directEmpty.Length).IsEqualTo(1);
        await Assert.That(directEmpty[0]).IsEqualTo(string.Empty);
        await Assert.That(directPair.Length).IsEqualTo(pairLength);
        await Assert.That(directPair[0]).IsEqualTo(string.Empty);
        await Assert.That(directPair[1]).IsEqualTo(string.Empty);
        await Assert.That(directMixed.Length).IsEqualTo(mixedLength);
        await Assert.That(directMixed[0]).IsEqualTo("x");
        await Assert.That(directMixed[1]).IsEqualTo(string.Empty);
        await Assert.That(directMixed[2]).IsEqualTo("y");
        await Assert.That(noFile.Arguments.Length).IsEqualTo(0);
        await Assert.That(withFile.Arguments.Length).IsEqualTo(1);
        await Assert.That(withFile.Arguments[0]).IsEqualTo("/tmp/rpf space%u");
        await Assert.That(emptyArgument.Arguments.Length).IsEqualTo(1);
        await Assert.That(emptyArgument.Arguments[0]).IsEqualTo(string.Empty);
    }

    /// <summary>Runs command-builder round trips while the GTK owner thread is active.</summary>
    /// <param name="harness">The isolated GTK launch harness.</param>
    /// <returns>The captured launch arguments for each command form.</returns>
    [SupportedOSPlatform("linux")]
    private static (string[] Literal, string[] Deferred, string[] Canonical, string[] Fallback) ProbeRecentCommand(RecentLaunchHarness harness)
    {
        const string Uri = "file:///tmp/rpf%20space%25u";
        const string SpecialArgument = "space ' \" \\ $ ` %u é😀";
        string[] prefix = [harness.ScriptPath, SpecialArgument, string.Empty];
        var literal = harness.Launch(GtkRecentLaunchCommand.Create(prefix, Uri, GtkRecentLaunchSuffixMode.Literal), Uri);
        var deferred = harness.Launch(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.DeferredPlaceholder), Uri, passFile: true);
        var canonical = harness.Launch(GtkRecentLaunchCommand.ForBookmark(Fallback, prefix), Uri);
        var fallback = harness.Launch(GtkRecentLaunchCommand.ForBookmark(harness.ScriptPath, ["/app", "bad\nargument"]), "file:///tmp/rpf-launch-item");
        return (literal.Arguments, deferred.Arguments, canonical.Arguments, fallback.Arguments);
    }
}

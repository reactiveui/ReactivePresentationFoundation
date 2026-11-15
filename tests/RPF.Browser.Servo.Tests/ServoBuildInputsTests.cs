// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text;
using RPF.Tools;

namespace RPF.Browser.Servo.Tests;

/// <summary>Checks the builder's first-party source fingerprint.</summary>
public class ServoBuildInputsTests
{
    /// <summary>The tool source directory.</summary>
    private const string Tools = "tools";

    /// <summary>The native source directory and fixture content.</summary>
    private const string Native = "native";

    /// <summary>The Servo source directory.</summary>
    private const string Servo = "rpf-servo";

    /// <summary>The selected native module.</summary>
    private const string Module = "module.rs";

    /// <summary>Records each selected input in stable ordinal order with its own byte hash.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CaptureSelectedSourcesProducesStableSortedHashes()
    {
        var root = Path.Combine(Path.GetTempPath(), $"servo-inputs-{Guid.NewGuid():N}");
        try
        {
            _ = Directory.CreateDirectory(Path.Combine(root, Tools));
            _ = Directory.CreateDirectory(Path.Combine(root, Native, Servo));
            const string Builder = "#:include Z.cs\n#:include A.cs\n";
            await File.WriteAllTextAsync(Path.Combine(root, Tools, "BuildServoEngine.cs"), Builder);
            await File.WriteAllTextAsync(Path.Combine(root, Tools, "A.cs"), "alpha");
            await File.WriteAllTextAsync(Path.Combine(root, Tools, "Z.cs"), "zeta");
            await File.WriteAllTextAsync(Path.Combine(root, Native, Servo, Module), Native);
            await File.WriteAllTextAsync(Path.Combine(root, Native, Servo, "unused.rs"), "unused");

            var manifest = await ServoBuildInputs.Capture(root, [Module]);
            var expected = $"{Hash(Native)}  native/rpf-servo/module.rs\n" +
                $"{Hash("alpha")}  tools/A.cs\n" +
                $"{Hash(Builder)}  tools/BuildServoEngine.cs\n" +
                $"{Hash("zeta")}  tools/Z.cs\n";
            await Assert.That(manifest).IsEqualTo(expected);
            await Assert.That(await ServoBuildInputs.Capture(root, [Module])).IsEqualTo(manifest);

            await File.WriteAllTextAsync(Path.Combine(root, Tools, "A.cs"), "changed");
            var changed = await ServoBuildInputs.Capture(root, [Module]);
            await Assert.That(changed).IsNotEqualTo(manifest);
            await Assert.That(changed).Contains($"{Hash("changed")}  tools/A.cs\n");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Fails when a selected input is missing instead of publishing an incomplete manifest.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CaptureMissingModuleThrows()
    {
        var root = Path.Combine(Path.GetTempPath(), $"servo-inputs-{Guid.NewGuid():N}");
        try
        {
            _ = Directory.CreateDirectory(Path.Combine(root, Tools));
            await File.WriteAllTextAsync(Path.Combine(root, Tools, "BuildServoEngine.cs"), string.Empty);
            await Assert.That(async () => await ServoBuildInputs.Capture(root, ["missing.rs"]))
                .Throws<DirectoryNotFoundException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Computes the expected hash of fixture bytes.</summary>
    /// <param name="value">The fixture text.</param>
    /// <returns>The uppercase SHA-256 hash.</returns>
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

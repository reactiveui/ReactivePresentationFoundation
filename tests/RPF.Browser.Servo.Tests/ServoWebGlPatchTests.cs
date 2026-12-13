// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Tools;

namespace RPF.Browser.Servo.Tests;

/// <summary>Checks the strict unified patch applier used for Servo's WebGL changes.</summary>
public sealed class ServoWebGlPatchTests
{
    /// <summary>The first patched file.</summary>
    private const string FirstFile = "one.rs";

    /// <summary>The number of files in the sample diff.</summary>
    private const int SampleFileCount = 2;

    /// <summary>The number of Servo files changed by the committed patch.</summary>
    private const int CommittedFileCount = 6;

    /// <summary>A two-file diff with one hunk each.</summary>
    private const string Patch = "--- a/one.rs\n+++ b/one.rs\n@@ -2,3 +2,3 @@\n a\n-b\n+B\n c\n--- a/two.rs\n+++ b/two.rs\n@@ -1,1 +1,2 @@\n x\n+y\n";

    /// <summary>Each file section is separated and the new-file header is dropped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SplitSeparatesFiles()
    {
        var sections = ServoWebGlPatch.Split(Patch);
        await Assert.That(sections.Count).IsEqualTo(SampleFileCount);
        await Assert.That(sections[0].Path).IsEqualTo(FirstFile);
        await Assert.That(sections[1].Path).IsEqualTo("two.rs");
        await Assert.That(sections[0].Lines.Contains("+++ b/one.rs")).IsFalse();
    }

    /// <summary>Hunks change exactly the expected lines.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApplyChangesMatchingContext()
    {
        var sections = ServoWebGlPatch.Split(Patch);
        await Assert.That(ServoWebGlPatch.Apply(FirstFile, "0\na\nb\nc\nd", sections[0].Lines)).IsEqualTo("0\na\nB\nc\nd");
        await Assert.That(ServoWebGlPatch.Apply("two.rs", "x", sections[1].Lines)).IsEqualTo("x\ny");
    }

    /// <summary>A drifted source is rejected rather than patched approximately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApplyRejectsChangedContext()
    {
        var sections = ServoWebGlPatch.Split(Patch);
        await Assert.That(() => ServoWebGlPatch.Apply(FirstFile, "0\na\nZ\nc\nd", sections[0].Lines)).Throws<InvalidDataException>();
    }

    /// <summary>The binding configuration gains the weak-reference entry exactly once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingsGainWeakReferenceEntry()
    {
        const string Path = "components/script_bindings/codegen/Bindings.conf";
        var result = ServoWebGlPatch.TransformBindings(Path, "x\n'WebGLRenderingContext': {\n");
        await Assert.That(result).Contains("'WebGLFramebuffer': {\n    'weakReferenceable': True,\n},");
        await Assert.That(ServoWebGlPatch.TransformBindings("other.conf", "x")).IsEqualTo("x");
        await Assert.That(static () => ServoWebGlPatch.TransformBindings(Path, string.Empty)).Throws<InvalidDataException>();
    }

    /// <summary>The committed patch splits into the six expected Servo files.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommittedPatchTargetsSixFiles()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "native", "rpf-servo", ServoWebGlPatch.PatchFile)))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("Repository root not found.");
        }

        var sections = ServoWebGlPatch.Split(await File.ReadAllTextAsync(Path.Combine(root, "native", "rpf-servo", ServoWebGlPatch.PatchFile)));
        await Assert.That(sections.Count).IsEqualTo(CommittedFileCount);
    }
}

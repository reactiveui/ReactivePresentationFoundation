// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Wpf.Skia.Tests;

/// <content>Checks that a fallback face of a font collection remembers its face index.</content>
public sealed partial class LinuxFontConfigFallbackTests
{
    /// <summary>The face of the collection that reports bold weight.</summary>
    private const int BoldFace = 1;

    /// <summary>A fallback face that is the second face of a collection is remembered with its file and face index.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveRecordsTheFaceIndexOfACollectionFace()
    {
        using var config = OpenConfig();
        var directory = Directory.CreateTempSubdirectory("rpf-collection-fallback-");
        try
        {
            var path = Path.Combine(directory.FullName, "Pair.ttc");
            await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.CreateSystemCollection(static index => ControlledTrueTypeFont.CreateFallbackFace("Pair", index == BoldFace, (BaseScalar, 1))));
            await Assert.That(config.Add(path)).IsTrue();
            var request = new Typeface(new(MissingFamily), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

            var resolved = config.Resolve(request, char.ConvertFromUtf32(BaseScalar), [], out var identity);
            using var face = resolved?.Face;

            await Assert.That(face).IsNotNull();
            await Assert.That(identity.Path).IsEqualTo(path);
            await Assert.That(identity.Index).IsEqualTo(BoldFace);
            var file = SkiaFontFiles.Find(face!);
            await Assert.That(file.Path).IsEqualTo(path);
            await Assert.That(file.FaceIndex).IsEqualTo(BoldFace);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>A face loaded from a named variable instance of a file is not remembered, because a glyph typeface cannot open an instance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RecordIgnoresNamedInstances()
    {
        const int instanceShift = 16;
        var directory = Directory.CreateTempSubdirectory("rpf-instance-");
        try
        {
            var path = Path.Combine(directory.FullName, "Plain.ttf");
            await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.CreateFallbackFace("Plain", false, (BaseScalar, 1)));
            using var plain = SkiaFontFiles.Record(SKTypeface.FromFile(path), path, 0);
            using var instance = SkiaFontFiles.Record(SKTypeface.FromFile(path), path, 1 << instanceShift);

            await Assert.That(SkiaFontFiles.Find(plain!).Path).IsEqualTo(path);
            await Assert.That(SkiaFontFiles.Find(instance!).Path).IsNull();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Compares bitmap-frame source factories with WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapFrameSourceContractTests
{
    /// <summary>Source-created frames retain their supplied metadata and image references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitFactoryPreservesReferencesAndPixels()
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] input = [3, 2, 1, byte.MaxValue];
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var thumbnail = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var metadata = new BitmapMetadata("gif");
        var contexts = new ReadOnlyCollection<ColorContext>([new ColorContext(PixelFormats.Bgra32)]);
        var frame = BitmapFrame.Create(source, thumbnail, metadata, contexts);
        byte[] output = new byte[Stride];
        frame.CopyPixels(output, Stride, 0);
        var cloned = (BitmapFrame)frame.Clone();
        bool frozenBefore = frame.IsFrozen;
        bool canFreeze = frame.CanFreeze;
        bool thumbnailSame = ReferenceEquals(frame.Thumbnail, thumbnail);
        bool metadataSame = ReferenceEquals(frame.Metadata, metadata);
        bool contextsSame = ReferenceEquals(frame.ColorContexts, contexts);
        bool cloneMetadataSame = ReferenceEquals(cloned.Metadata, metadata);
        bool cloneThumbnailSame = ReferenceEquals(cloned.Thumbnail, thumbnail);
        bool cloneContextsSame = ReferenceEquals(cloned.ColorContexts, contexts);
        bool decoderNull = frame.Decoder is null;
        bool writerNull = frame.CreateInPlaceBitmapMetadataWriter() is null;
        frame.BaseUri = new("https://example.test/base/");
        Uri? baseUri = frame.BaseUri;
        frame.Freeze();
        bool frozenAfter = frame.IsFrozen;
        bool metadataFrozen = metadata.IsFrozen;

        await Assert.That(Convert.ToHexString(output)).IsEqualTo("030201FF");
        await Assert.That(frozenBefore).IsFalse();
        await Assert.That(canFreeze).IsTrue();
        await Assert.That(thumbnailSame).IsTrue();
        await Assert.That(metadataSame).IsTrue();
        await Assert.That(contextsSame).IsTrue();
        await Assert.That(cloneMetadataSame).IsFalse();
        await Assert.That(cloneThumbnailSame).IsTrue();
        await Assert.That(cloneContextsSame).IsTrue();
        await Assert.That(decoderNull).IsTrue();
        await Assert.That(writerNull).IsTrue();
        await Assert.That(baseUri).IsNull();
        await Assert.That(frozenAfter).IsTrue();
        await Assert.That(metadataFrozen).IsFalse();
    }

    /// <summary>All source factory overloads reject a missing bitmap source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceFactoriesRejectNullSource()
    {
        const string SourceParameter = "source";
        var first = await Assert.That(static () => BitmapFrame.Create((BitmapSource)null!)).ThrowsExactly<ArgumentNullException>();
        var second = await Assert.That(static () => BitmapFrame.Create((BitmapSource)null!, null!)).ThrowsExactly<ArgumentNullException>();
        var third = await Assert.That(static () => BitmapFrame.Create((BitmapSource)null!, null!, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(first!.ParamName).IsEqualTo(SourceParameter);
        await Assert.That(second!.ParamName).IsEqualTo(SourceParameter);
        await Assert.That(third!.ParamName).IsEqualTo(SourceParameter);
    }
}

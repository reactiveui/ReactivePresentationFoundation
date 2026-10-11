// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks propagation of bitmap download events through conversions.</summary>
public sealed class BitmapDownloadChainTests
{
    /// <summary>Refreshes each conversion before forwarding a source completion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionRebuildsAndNotifiesConvertedChain()
    {
        const int CompletedWidth = 2;
        var source = CreateBitmap(1);
        var formatted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null!, 0);
        var context = new ColorContext(PixelFormats.Default);
        var converted = new ColorConvertedBitmap(formatted, context, context, PixelFormats.Bgra32);
        int formatCompletions = 0;
        int colorCompletions = 0;
        int widthAtCompletion = 0;
        formatted.DownloadCompleted += (_, _) => formatCompletions++;
        converted.DownloadCompleted += (_, _) =>
        {
            colorCompletions++;
            widthAtCompletion = converted.PixelWidth;
        };

        source.ReplaceClonedSnapshot(CreateBitmap(CompletedWidth));
        source.RaiseDownloadCompleted();
        source.RaiseDownloadCompleted();
        await Assert.That(formatted.PixelWidth).IsEqualTo(CompletedWidth);
        await Assert.That(converted.PixelWidth).IsEqualTo(CompletedWidth);
        await Assert.That(widthAtCompletion).IsEqualTo(CompletedWidth);
        await Assert.That(formatCompletions).IsEqualTo(1);
        await Assert.That(colorCompletions).IsEqualTo(1);
    }

    /// <summary>Clones attach to their own source and do not complete the original conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonedChainCompletesIndependently()
    {
        const int CompletedWidth = 2;
        var source = CreateBitmap(1);
        var formatted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null!, 0);
        int completions = 0;
        formatted.DownloadCompleted += (_, _) => completions++;
        var clone = formatted.Clone();
        clone.Source.ReplaceClonedSnapshot(CreateBitmap(CompletedWidth));
        clone.Source.RaiseDownloadCompleted();
        await Assert.That(clone.PixelWidth).IsEqualTo(CompletedWidth);
        await Assert.That(formatted.PixelWidth).IsEqualTo(1);
        await Assert.That(completions).IsEqualTo(1);
        source.RaiseDownloadCompleted();
        await Assert.That(completions).IsEqualTo(CompletedWidth);
    }

    /// <summary>Forwards progress and failure to each link and detaches after failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressAndFailureTraverseConvertedChain()
    {
        const int Progress = 37;
        var source = CreateBitmap(1);
        var formatted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null!, 0);
        var context = new ColorContext(PixelFormats.Default);
        var converted = new ColorConvertedBitmap(formatted, context, context, PixelFormats.Bgra32);
        var progress = new DownloadProgressEventArgs(Progress);
        var failure = new ExceptionEventArgs(new InvalidOperationException());
        DownloadProgressEventArgs? receivedProgress = null;
        ExceptionEventArgs? receivedFailure = null;
        int failures = 0;
        converted.DownloadProgress += (_, args) => receivedProgress = args;
        converted.DownloadFailed += (_, args) =>
        {
            receivedFailure = args;
            failures++;
        };
        source.RaiseDownloadProgress(progress);
        source.RaiseDownloadFailed(failure);
        source.RaiseDownloadFailed(failure);
        await Assert.That(receivedProgress).IsSameReferenceAs(progress);
        await Assert.That(receivedFailure).IsSameReferenceAs(failure);
        await Assert.That(failures).IsEqualTo(1);
    }

    /// <summary>Creates a transparent source bitmap.</summary>
    /// <param name="width">The requested width.</param>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateBitmap(int width)
    {
        const int Dpi = 96;
        const int Channels = 4;
        int stride = width * Channels;
        return BitmapSource.Create(width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[stride], stride);
    }
}

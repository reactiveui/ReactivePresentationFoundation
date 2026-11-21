// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataInPlaceFixtures;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks that in-place metadata writers update the extension blocks and descriptors of a GIF file inside the original stream.</summary>
[NotInParallel]
public sealed class BitmapMetadataInPlaceGifTests
{
    /// <summary>The query of the comment text.</summary>
    private const string CommentQuery = "/commentext/TextEntry";

    /// <summary>The query of the application data.</summary>
    private const string ApplicationDataQuery = "/appext/Data";

    /// <summary>The query of the background color index.</summary>
    private const string BackgroundQuery = "/logscrdesc/BackgroundColorIndex";

    /// <summary>The query of the frame delay.</summary>
    private const string DelayQuery = "/grctlext/Delay";

    /// <summary>The number of frames of the fixture.</summary>
    private const int TwoFrames = 2;

    /// <summary>The identifier and authentication code of the application extension of the fixture.</summary>
    private const string ApplicationId = "TESTAPP11.0";

    /// <summary>The text of the comment of the fixture, eleven characters.</summary>
    private const string Comment = "hello world";

    /// <summary>The delay of the first frame.</summary>
    private const ushort FirstDelay = 10;

    /// <summary>The delay of the second frame.</summary>
    private const ushort SecondDelay = 20;

    /// <summary>The delay written by the tests.</summary>
    private const ushort NewDelay = 55;

    /// <summary>The disposal method written by the tests.</summary>
    private const byte NewDisposal = 3;

    /// <summary>The disposal method of the second frame, as stored in the packed field.</summary>
    private const byte SecondPacked = 0x08;

    /// <summary>The image position written by the tests.</summary>
    private const ushort NewLeft = 2;

    /// <summary>The shorter application data written by the tests.</summary>
    private static readonly byte[] ShorterData = [9, 8, 7, 6];

    /// <summary>The application data of the fixture.</summary>
    private static readonly byte[] ApplicationData = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];

    /// <summary>A shorter comment is saved and the freed bytes become an extension that readers skip, so the file keeps its length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShorterCommentIsSavedWithFiller()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer => writer.SetQuery(CommentQuery, "hi"));
        var mismatches = Check(
            RereadContainer(stream),
            $"{CommentQuery} => string:hi",
            $"{BackgroundQuery} => byte:5");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A comment of the same size or with a three-byte leftover is saved.</summary>
    /// <param name="text">The new comment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("HELLO WORLD")]
    [Arguments("hello wo")]
    public async Task CommentOfFittingSizeIsSaved(string text)
    {
        var stream = CreateStream();
        var saved = SaveContainer(stream, writer => writer.SetQuery(CommentQuery, text));
        var mismatches = Check(RereadContainer(stream), $"{CommentQuery} => string:{text}");
        await Assert.That(saved).IsTrue();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A comment that is too long or leaves a gap of one, two or four bytes that no filler can cover is rejected.</summary>
    /// <param name="text">The new comment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("hello world!")]
    [Arguments("hello worl")]
    [Arguments("hello wor")]
    [Arguments("hellowo")]
    public async Task CommentThatCannotBePaddedIsRejected(string text)
    {
        var stream = CreateStream();
        var before = stream.ToArray();
        var saved = SaveContainer(stream, writer => writer.SetQuery(CommentQuery, text));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>A removed comment block disappears completely for a fresh decode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedCommentBlockDisappears()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer => writer.RemoveQuery("/commentext"));
        var mismatches = Check(RereadContainer(stream), $"{CommentQuery} => null", $"{BackgroundQuery} => byte:5");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Application data that is shorter is saved; the application identifier can be replaced by one of the same size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationExtensionIsSaved()
    {
        var stream = CreateStream();
        var length = stream.Length;
        var saved = SaveContainer(stream, static writer =>
        {
            writer.SetQuery(ApplicationDataQuery, ShorterData);
            writer.SetQuery("/appext/Application", "OTHERAPP22.0"u8[..ApplicationId.Length].ToArray());
        });
        var mismatches = Check(
            RereadContainer(stream),
            $"{ApplicationDataQuery} => byte[]:9,8,7,6",
            "/appext/Application => byte[]:79,84,72,69,82,65,80,80,50,50,46",
            $"{CommentQuery} => string:{Comment}");
        await Assert.That(saved).IsTrue();
        await Assert.That(stream.Length).IsEqualTo(length);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>Application data that is larger than the existing extension is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OversizedApplicationDataIsRejected()
    {
        var stream = CreateStream();
        var saved = SaveContainer(stream, static writer => writer.SetQuery(ApplicationDataQuery, new byte[ApplicationData.Length + 1]));
        await Assert.That(saved).IsFalse();
    }

    /// <summary>The graphics control fields of a frame are saved in that frame only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GraphicsControlOfOneFrameIsSaved()
    {
        var stream = CreateStream();
        var saved = SaveFrame(stream, TwoFrames, 1, static writer =>
        {
            writer.SetQuery(DelayQuery, NewDelay);
            writer.SetQuery("/grctlext/Disposal", NewDisposal);
            writer.SetQuery("/grctlext/UserInputFlag", true);
        });
        var first = Check(Reread(stream, TwoFrames, 0), $"{DelayQuery} => uint16:{FirstDelay}", "/grctlext/Disposal => byte:0");
        var second = Check(
            Reread(stream, TwoFrames, 1),
            $"{DelayQuery} => uint16:{NewDelay}",
            $"/grctlext/Disposal => byte:{NewDisposal}",
            "/grctlext/UserInputFlag => boolean:True");
        await Assert.That(saved).IsTrue();
        await Assert.That(first).IsEqualTo(string.Empty);
        await Assert.That(second).IsEqualTo(string.Empty);
    }

    /// <summary>The position of an image can be saved; its size cannot, because that would not match the pixel data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImagePositionIsSavedButSizeIsRejected()
    {
        var stream = CreateStream();
        var moved = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery("/imgdesc/Left", NewLeft));
        var resized = SaveFrame(stream, TwoFrames, 0, static writer => writer.SetQuery("/imgdesc/Width", NewDelay));
        var mismatches = Check(Reread(stream, TwoFrames, 0), $"/imgdesc/Left => uint16:{NewLeft}", "/imgdesc/Top => uint16:0");
        await Assert.That(moved).IsTrue();
        await Assert.That(resized).IsFalse();
        await Assert.That(mismatches).IsEqualTo(string.Empty);
    }

    /// <summary>A block the file does not have, such as a comment in a file without one, is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewBlockIsRejected()
    {
        var stream = new MemoryStream(Gif(GifControl(0, FirstDelay, 0), GifImage(0, 0, 0)));
        var before = stream.ToArray();
        var saved = SaveContainer(stream, static writer => writer.SetQuery(CommentQuery, "x"));
        await Assert.That(saved).IsFalse();
        await Assert.That(stream.ToArray().AsSpan().SequenceEqual(before)).IsTrue();
    }

    /// <summary>The frame writer of a GIF starts with the frame block and the decoder writer with the container block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WritersStartWithTheirOwnBlocks()
    {
        var stream = CreateStream();
        var frame = string.Empty;
        var container = string.Empty;
        WithHost(TwoFrames, () =>
        {
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default);
            frame = Describe(decoder.Frames[0].CreateInPlaceBitmapMetadataWriter()!.GetQuery(DelayQuery));
            container = Describe(decoder.CreateInPlaceBitmapMetadataWriter().GetQuery(CommentQuery));
        });
        await Assert.That(frame).IsEqualTo($"uint16:{FirstDelay}");
        await Assert.That(container).IsEqualTo($"string:{Comment}");
    }

    /// <summary>Creates a writable stream that holds a two-frame GIF file with extensions.</summary>
    /// <returns>The stream, positioned at the start.</returns>
    private static MemoryStream CreateStream() => new(Gif(
        GifApplication(ApplicationId, ApplicationData),
        GifComment(Comment),
        GifControl(0, FirstDelay, 0),
        GifImage(0, 0, 0),
        GifControl(SecondPacked, SecondDelay, 0),
        GifImage(1, 1, 0)));
}

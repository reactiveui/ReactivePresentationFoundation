// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>Video decoding and conversion to RGBA.</summary>
internal sealed partial class MediaDecoder
{
    /// <summary>The AVPixelFormat of 8-bit RGBA.</summary>
    private const int PixelFormatRgba = 26;

    /// <summary>The libswscale bilinear scaling flag.</summary>
    private const int ScaleBilinear = 2;

    /// <summary>The libswscale colour matrix for BT.709.</summary>
    private const int ColorMatrix709 = 1;

    /// <summary>The libswscale colour matrix for BT.601.</summary>
    private const int ColorMatrix601 = 5;

    /// <summary>The libswscale colour matrix for BT.2020.</summary>
    private const int ColorMatrix2020 = 9;

    /// <summary>The AVColorSpace of BT.709.</summary>
    private const int ColorSpaceBt709 = 1;

    /// <summary>The AVColorSpace of BT.2020 non-constant luminance.</summary>
    private const int ColorSpaceBt2020NonConstant = 9;

    /// <summary>The AVColorSpace of BT.2020 constant luminance.</summary>
    private const int ColorSpaceBt2020Constant = 10;

    /// <summary>The AVColorTransferCharacteristic that is unspecified.</summary>
    private const int TransferUnspecified = 2;

    /// <summary>The AVColorTransferCharacteristic of PQ (SMPTE 2084).</summary>
    private const int TransferPq = 16;

    /// <summary>The AVColorTransferCharacteristic of HLG (ARIB STD-B67).</summary>
    private const int TransferHlg = 18;

    /// <summary>The AVColorRange of full-range (JPEG) video.</summary>
    private const int RangeFull = 2;

    /// <summary>The AVColorSpace that is unspecified.</summary>
    private const int ColorSpaceUnspecified = 2;

    /// <summary>The AVColorRange that is unspecified.</summary>
    private const int Unspecified = 0;

    /// <summary>The number of plane slots passed to the scaler.</summary>
    private const int PlaneCount = 4;

    /// <summary>The 16.16 fixed-point value of one, used for contrast and saturation.</summary>
    private const int FixedPointOne = 1 << 16;

    /// <summary>The time a late frame may be held before a preview is shown, in milliseconds.</summary>
    private const long LatePreviewMilliseconds = 100;

    /// <summary>The scaler, or zero.</summary>
    private nint _scaler;

    /// <summary>The timing of the held late frame, or null.</summary>
    private (long Pts, long Duration)? _lateTiming;

    /// <summary>The time after which a held late frame is shown as a preview.</summary>
    private long _latePreviewDeadline = Environment.TickCount64 + LatePreviewMilliseconds;

    /// <summary>Receives a video frame from the decoder and turns it into an item.</summary>
    /// <param name="staleCutoff">Returns the time before which a frame is too late, or null.</param>
    /// <returns>An item, or null when no video frame was ready.</returns>
    private DecodedItem? NextVideo(Func<long?> staleCutoff)
    {
        if (_videoDrained)
        {
            return null;
        }

        var got = UnsafeNativeMethods.ReceiveFrame(_video, _frame);
        if (got == 0)
        {
            return OnVideoFrame(staleCutoff);
        }

        if (got == EndOfFile)
        {
            _videoDrained = true;
            if (_lateTiming is { } held)
            {
                _lateTiming = null;
                UnsafeNativeMethods.MoveFrameReference(_frame, _lateFrame);
                return ConvertAndRelease(held.Pts, held.Duration, false, true);
            }

            return null;
        }

        return got == -ErrorAgain ? null : throw new InvalidOperationException("Video decoder receive failed");
    }

    /// <summary>Handles a freshly decoded video frame: hold it if it is late, otherwise convert it.</summary>
    /// <param name="staleCutoff">Returns the time before which a frame is too late, or null.</param>
    /// <returns>The item.</returns>
    private DecodedItem OnVideoFrame(Func<long?> staleCutoff)
    {
        var (pts, duration) = VideoTiming();
        if (staleCutoff() is { } cutoff && pts + duration < cutoff)
        {
            if (Environment.TickCount64 >= _latePreviewDeadline)
            {
                var discarded = _lateTiming is not null;
                _lateTiming = null;
                UnsafeNativeMethods.UnreferenceFrame(_lateFrame);
                _latePreviewDeadline = Environment.TickCount64 + LatePreviewMilliseconds;
                return ConvertAndRelease(pts, duration, discarded, true);
            }

            // Keep one decoder reference rather than an RGBA copy; the last late frame is still shown if EOF proves no newer one exists.
            var replaced = _lateTiming is not null;
            UnsafeNativeMethods.UnreferenceFrame(_lateFrame);
            UnsafeNativeMethods.MoveFrameReference(_lateFrame, _frame);
            _lateTiming = (pts, duration);
            return DecodedItem.FromDropped(pts, duration, replaced);
        }

        var discardedLate = _lateTiming is not null;
        _lateTiming = null;
        UnsafeNativeMethods.UnreferenceFrame(_lateFrame);
        _latePreviewDeadline = Environment.TickCount64 + LatePreviewMilliseconds;
        return ConvertAndRelease(pts, duration, discardedLate, false);
    }

    /// <summary>Converts the frame in <c>_frame</c> and releases it.</summary>
    /// <param name="pts">The presentation time.</param>
    /// <param name="duration">The duration.</param>
    /// <param name="discardedLate">Whether a held late frame was discarded.</param>
    /// <param name="latePreview">Whether this is a late preview.</param>
    /// <returns>The video item.</returns>
    private DecodedItem ConvertAndRelease(long pts, long duration, bool discardedLate, bool latePreview)
    {
        try
        {
            return DecodedItem.FromVideo(ConvertPicture(pts, duration, discardedLate, latePreview));
        }
        finally
        {
            UnsafeNativeMethods.UnreferenceFrame(_frame);
        }
    }

    /// <summary>Reads the presentation time and duration of the decoded video frame.</summary>
    /// <returns>The time and duration in ticks.</returns>
    private (long Pts, long Duration) VideoTiming()
    {
        var best = AvMemory.ReadInt64(_frame, _layout.FrameBestEffort);
        var pts = best == NoTimestamp
            ? _fallbackVideo
            : (_videoTimeBase.ToTicks(best) ?? throw new InvalidOperationException("Video timestamp overflow")) - _startTicks;
        var duration = _videoTimeBase.ToTicks(AvMemory.ReadInt64(_frame, _layout.FrameDuration)) is > 0 and var ticks
            ? ticks
            : MediaTicks.DefaultFrameDuration;
        _fallbackVideo = pts + duration;
        return (pts, duration);
    }

    /// <summary>Converts the decoded frame to tightly packed RGBA.</summary>
    /// <param name="pts">The presentation time.</param>
    /// <param name="duration">The duration.</param>
    /// <param name="discardedLate">Whether a held late frame was discarded.</param>
    /// <param name="latePreview">Whether this is a late preview.</param>
    /// <returns>The picture.</returns>
    private VideoPicture ConvertPicture(long pts, long duration, bool discardedLate, bool latePreview)
    {
        var transfer = AvMemory.ReadInt32(_frame, _layout.FrameTransfer);
        if (transfer == TransferUnspecified)
        {
            transfer = AvMemory.ReadInt32(_video, _layout.CodecTransfer);
        }

        if (transfer is TransferPq or TransferHlg)
        {
            throw new InvalidOperationException("HDR requires tone mapping unavailable in provider v1");
        }

        if (UnsafeNativeMethods.ApplyCropping(_frame, 0) < 0)
        {
            throw new InvalidOperationException("Invalid decoded video crop");
        }

        var width = AvMemory.ReadInt32(_frame, AvLayout.FrameWidth);
        var height = AvMemory.ReadInt32(_frame, AvLayout.FrameHeight);
        ValidateVideoSize(width, height);
        var format = AvMemory.ReadInt32(_frame, AvLayout.FrameFormat);
        if (format < 0)
        {
            throw new InvalidOperationException("Unsupported decoded pixel format");
        }

        PrepareScaler(width, height, format);
        var stride = width * BytesPerPixel;
        var pixels = GC.AllocateUninitializedArray<byte>(stride * height, pinned: true);
        ScaleInto(pixels, stride, height);
        return new(pixels, width, height, pts, duration, discardedLate, latePreview);
    }

    /// <summary>Creates the scaler and applies the frame's colour matrix and range.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="format">The source pixel format.</param>
    private void PrepareScaler(int width, int height, int format)
    {
        _scaler = UnsafeNativeMethods.GetCachedScaler(_scaler, width, height, format, width, height, PixelFormatRgba, ScaleBilinear, 0, 0, 0);
        if (_scaler == 0)
        {
            throw new InvalidOperationException("Cannot initialize video converter");
        }

        // Some decoders omit frame colour metadata that the container supplied; fall back to the codec's values.
        var space = AvMemory.ReadInt32(_frame, _layout.FrameColorSpace);
        if (space == ColorSpaceUnspecified)
        {
            space = AvMemory.ReadInt32(_video, _layout.CodecColorSpace);
        }

        var range = AvMemory.ReadInt32(_frame, _layout.FrameColorRange);
        if (range == Unspecified)
        {
            range = AvMemory.ReadInt32(_video, _layout.CodecColorRange);
        }

        var matrix = space switch
        {
            ColorSpaceBt709 => ColorMatrix709,
            ColorSpaceBt2020NonConstant or ColorSpaceBt2020Constant => ColorMatrix2020,
            _ => ColorMatrix601,
        };
        var coefficients = UnsafeNativeMethods.GetCoefficients(matrix);
        var sourceRange = range == RangeFull ? 1 : 0;
        if (UnsafeNativeMethods.SetColorspaceDetails(_scaler, coefficients, sourceRange, coefficients, 1, 0, FixedPointOne, FixedPointOne) >= 0)
        {
            return;
        }

        throw new InvalidOperationException("Unsupported video color conversion");
    }
}

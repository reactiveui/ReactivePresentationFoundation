// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;

namespace RPF.Wpf.Skia;

/// <summary>Decodes the original sixteen-bit samples of supported PNG images.</summary>
internal static class Png16NativePixels
{
    /// <summary>Size of the signature and IHDR chunk.</summary>
    private const int HeaderSize = 33;

    /// <summary>Chunk length, type, and CRC size.</summary>
    private const int ChunkOverhead = 12;

    /// <summary>Offset of the width field.</summary>
    private const int WidthOffset = 16;

    /// <summary>Offset of the height field.</summary>
    private const int HeightOffset = 20;

    /// <summary>Offset of the bit depth field.</summary>
    private const int DepthOffset = 24;

    /// <summary>Offset of the color type field.</summary>
    private const int ColorOffset = 25;

    /// <summary>Offset of the compression method field.</summary>
    private const int CompressionOffset = 26;

    /// <summary>Offset of the filter method field.</summary>
    private const int FilterOffset = 27;

    /// <summary>Offset of the interlace method field.</summary>
    private const int InterlaceOffset = 28;

    /// <summary>Supported sample depth in bits.</summary>
    private const int SampleDepth = 16;

    /// <summary>Grayscale color type.</summary>
    private const int Grayscale = 0;

    /// <summary>Truecolor color type.</summary>
    private const int Truecolor = 2;

    /// <summary>Grayscale with alpha color type.</summary>
    private const int GrayscaleAlpha = 4;

    /// <summary>Truecolor with alpha color type.</summary>
    private const int TruecolorAlpha = 6;

    /// <summary>Number of grayscale and alpha channels.</summary>
    private const int GrayAlphaChannels = 2;

    /// <summary>Number of color channels.</summary>
    private const int ColorChannels = 3;

    /// <summary>Number of color and alpha channels.</summary>
    private const int AlphaChannels = 4;

    /// <summary>Offset of the chunk type.</summary>
    private const int ChunkTypeOffset = 4;

    /// <summary>Offset of the chunk body.</summary>
    private const int ChunkBodyOffset = 8;

    /// <summary>Up filter code.</summary>
    private const int UpFilter = 2;

    /// <summary>Average filter code.</summary>
    private const int AverageFilter = 3;

    /// <summary>Highest valid filter code.</summary>
    private const int MaxFilter = 4;

    /// <summary>Decodes supported PNG samples into little-endian WPF pixel words.</summary>
    /// <param name="data">The encoded PNG image.</param>
    /// <param name="width">The expected image width.</param>
    /// <param name="height">The expected image height.</param>
    /// <param name="pixels">The resulting packed pixels.</param>
    /// <param name="format">The resulting pixel format.</param>
    /// <returns>Whether the source uses a supported PNG format.</returns>
    internal static bool TryDecode(ReadOnlySpan<byte> data, int width, int height, out byte[] pixels, out PixelFormat format)
    {
        pixels = [];
        format = default;
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        if (!IsSupported(data, signature))
        {
            return false;
        }

        if (data.Length < HeaderSize)
        {
            throw new FormatException("PNG header is truncated.");
        }

        int colorType = data[ColorOffset];
        using var compressed = new MemoryStream();
        byte[]? key = ReadChunks(data, colorType, compressed);
        ValidateHeader(data, width, height);
        int outputChannels = GetOutputChannels(colorType, key);
        long pixelCount = (long)width * height;
        if (pixelCount > int.MaxValue / (outputChannels * sizeof(ushort)))
        {
            throw new FormatException("PNG dimensions exceed the decoder limit.");
        }

        pixels = new byte[(int)pixelCount * outputChannels * sizeof(ushort)];
        format = outputChannels switch { 1 => PixelFormats.Gray16, ColorChannels => PixelFormats.Rgb48, _ => PixelFormats.Rgba64 };
        compressed.Position = 0;
        try
        {
            using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
            DecodePasses(zlib, pixels, (width, height), (colorType, key, outputChannels), data[InterlaceOffset] == 1);
            if (zlib.ReadByte() != -1)
            {
                throw new FormatException("PNG contains excess decompressed image data.");
            }
        }
        catch (InvalidDataException exception)
        {
            throw new FormatException("PNG image data is invalid.", exception);
        }

        return true;
    }

    /// <summary>Returns the native output channel count for a color type and transparency key.</summary>
    /// <param name="colorType">The PNG color type.</param>
    /// <param name="key">The optional transparency key.</param>
    /// <returns>The output channel count.</returns>
    private static int GetOutputChannels(int colorType, byte[]? key) => (colorType, key is null) switch
    {
        (Grayscale, true) => 1,
        (Truecolor, true) => ColorChannels,
        _ => AlphaChannels,
    };

    /// <summary>Checks the signature, sample depth, and supported color types.</summary>
    /// <param name="data">Encoded PNG bytes.</param>
    /// <param name="signature">Expected PNG signature and header prefix.</param>
    /// <returns>Whether the image is supported.</returns>
    private static bool IsSupported(ReadOnlySpan<byte> data, ReadOnlySpan<byte> signature) =>
        data.Length > ColorOffset && data.StartsWith(signature) && data[DepthOffset] == SampleDepth &&
        data[ColorOffset] is Grayscale or Truecolor or GrayscaleAlpha or TruecolorAlpha;

    /// <summary>Validates the dimensions and PNG encoding methods.</summary>
    /// <param name="data">Encoded PNG bytes.</param>
    /// <param name="width">Expected width.</param>
    /// <param name="height">Expected height.</param>
    private static void ValidateHeader(ReadOnlySpan<byte> data, int width, int height)
    {
        uint actualWidth = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(WidthOffset, sizeof(uint)));
        uint actualHeight = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(HeightOffset, sizeof(uint)));
        if (width > 0 && height > 0 && actualWidth == (uint)width && actualHeight == (uint)height && data[CompressionOffset] == 0 && data[FilterOffset] == 0 && data[InterlaceOffset] <= 1)
        {
            return;
        }

        throw new FormatException("PNG header has invalid dimensions or methods.");
    }

    /// <summary>Collects image data and the optional transparency key.</summary>
    /// <param name="data">Encoded PNG bytes.</param>
    /// <param name="colorType">PNG color type.</param>
    /// <param name="compressed">Destination for compressed image data.</param>
    /// <returns>The optional transparency key.</returns>
    private static byte[]? ReadChunks(ReadOnlySpan<byte> data, int colorType, MemoryStream compressed)
    {
        (byte[]? Key, bool ImageData, bool ImageDataEnded) state = default;
        for (int offset = HeaderSize; offset <= data.Length - ChunkOverhead;)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, sizeof(uint)));
            if (length > (uint)(data.Length - offset - ChunkOverhead))
            {
                throw new FormatException("PNG chunk is truncated.");
            }

            ReadOnlySpan<byte> type = data.Slice(offset + ChunkTypeOffset, sizeof(uint));
            ReadOnlySpan<byte> body = data.Slice(offset + ChunkBodyOffset, (int)length);
            if (ProcessChunk(type, body, colorType, compressed, ref state))
            {
                return state.Key;
            }

            offset += (int)length + ChunkOverhead;
        }

        throw new FormatException("PNG image data is incomplete.");
    }

    /// <summary>Processes one chunk and reports whether the end chunk was reached.</summary>
    /// <param name="type">Chunk type.</param>
    /// <param name="body">Chunk body.</param>
    /// <param name="colorType">PNG color type.</param>
    /// <param name="compressed">Destination for compressed image data.</param>
    /// <param name="state">Chunk processing state.</param>
    /// <returns>Whether this is the end chunk.</returns>
    private static bool ProcessChunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> body, int colorType, MemoryStream compressed, ref (byte[]? Key, bool ImageData, bool ImageDataEnded) state)
    {
        if (type.SequenceEqual("tRNS"u8))
        {
            ReadTransparency(body, colorType, ref state);
        }
        else if (type.SequenceEqual("IDAT"u8))
        {
            if (state.ImageDataEnded || compressed.Length + body.Length > int.MaxValue)
            {
                throw new FormatException("PNG image data chunks are invalid or too large.");
            }

            state.ImageData = true;
            compressed.Write(body);
        }
        else if (type.SequenceEqual("IEND"u8))
        {
            if (!body.IsEmpty || !state.ImageData)
            {
                throw new FormatException("PNG end chunk is invalid.");
            }

            return true;
        }
        else if (state.ImageData)
        {
            state.ImageDataEnded = true;
        }

        return false;
    }

    /// <summary>Reads transparency for color types without an alpha channel.</summary>
    /// <param name="body">Transparency chunk body.</param>
    /// <param name="colorType">PNG color type.</param>
    /// <param name="state">Chunk processing state.</param>
    private static void ReadTransparency(ReadOnlySpan<byte> body, int colorType, ref (byte[]? Key, bool ImageData, bool ImageDataEnded) state)
    {
        if (colorType is GrayscaleAlpha or TruecolorAlpha)
        {
            return;
        }

        int expectedLength = colorType == Grayscale ? sizeof(ushort) : ColorChannels * sizeof(ushort);
        if (state.ImageData || state.Key is not null || body.Length != expectedLength)
        {
            throw new FormatException("PNG transparency chunk is invalid.");
        }

        state.Key = body.ToArray();
    }

    /// <summary>Decodes the non-interlaced image or all Adam7 passes.</summary>
    /// <param name="input">Decompressed image data.</param>
    /// <param name="pixels">Output pixel buffer.</param>
    /// <param name="size">Image dimensions.</param>
    /// <param name="encoding">Color type, key, and output channel count.</param>
    /// <param name="interlaced">Whether the image uses Adam7 interlacing.</param>
    private static void DecodePasses(Stream input, byte[] pixels, (int Width, int Height) size, (int ColorType, byte[]? Key, int OutputChannels) encoding, bool interlaced)
    {
        ReadOnlySpan<int> horizontalStarts = [0, 4, 0, 2, 0, 1, 0];
        ReadOnlySpan<int> verticalStarts = [0, 0, 4, 0, 2, 0, 1];
        ReadOnlySpan<int> horizontalSteps = [8, 8, 4, 4, 2, 2, 1];
        ReadOnlySpan<int> verticalSteps = [8, 8, 8, 4, 4, 2, 2];
        int inputChannels = encoding.ColorType switch { Grayscale => 1, Truecolor => ColorChannels, GrayscaleAlpha => GrayAlphaChannels, _ => AlphaChannels };
        int passes = interlaced ? horizontalStarts.Length : 1;
        for (int pass = 0; pass < passes; pass++)
        {
            int horizontalStart = interlaced ? horizontalStarts[pass] : 0;
            int verticalStart = interlaced ? verticalStarts[pass] : 0;
            int horizontalStep = interlaced ? horizontalSteps[pass] : 1;
            int verticalStep = interlaced ? verticalSteps[pass] : 1;
            int passWidth = PassSize(size.Width, horizontalStart, horizontalStep);
            int passHeight = PassSize(size.Height, verticalStart, verticalStep);
            if (passWidth == 0 || passHeight == 0)
            {
                continue;
            }

            DecodePass(input, pixels, size.Width, encoding, inputChannels, (horizontalStart, verticalStart, horizontalStep, verticalStep, passWidth, passHeight));
        }
    }

    /// <summary>Calculates the number of samples in one pass dimension.</summary>
    /// <param name="size">Image dimension.</param>
    /// <param name="start">Starting coordinate.</param>
    /// <param name="step">Distance between samples.</param>
    /// <returns>The number of samples.</returns>
    private static int PassSize(int size, int start, int step) => size <= start ? 0 : 1 + ((size - start - 1) / step);

    /// <summary>Decodes each filtered row in a pass into the output image.</summary>
    /// <param name="input">Decompressed image data.</param>
    /// <param name="pixels">Output pixel buffer.</param>
    /// <param name="width">Image width.</param>
    /// <param name="encoding">Color type, key, and output channel count.</param>
    /// <param name="inputChannels">Input channel count.</param>
    /// <param name="pass">Pass position, steps, and dimensions.</param>
    private static void DecodePass(
        Stream input,
        byte[] pixels,
        int width,
        (int ColorType, byte[]? Key, int OutputChannels) encoding,
        int inputChannels,
        (int X, int Y, int Dx, int Dy, int Width, int Height) pass)
    {
        int bytesPerPixel = inputChannels * sizeof(ushort);
        int rowSize = checked(pass.Width * bytesPerPixel);
        var previous = new byte[rowSize];
        var row = new byte[rowSize];
        for (int y = 0; y < pass.Height; y++)
        {
            int filter = input.ReadByte();
            if (filter is < 0 or > MaxFilter)
            {
                throw new FormatException("PNG row filter is invalid or missing.");
            }

            try
            {
                input.ReadExactly(row);
            }
            catch (EndOfStreamException exception)
            {
                throw new FormatException("PNG row is truncated.", exception);
            }

            Unfilter(row, previous, bytesPerPixel, filter);
            for (int x = 0; x < pass.Width; x++)
            {
                int destination = (((pass.Y + (y * pass.Dy)) * width) + pass.X + (x * pass.Dx)) * encoding.OutputChannels * sizeof(ushort);
                WritePixel(row.AsSpan(x * bytesPerPixel, bytesPerPixel), pixels.AsSpan(destination), encoding.ColorType, encoding.Key);
            }

            (row, previous) = (previous, row);
        }
    }

    /// <summary>Reverses a PNG row filter in place.</summary>
    /// <param name="row">Current filtered row.</param>
    /// <param name="previous">Previous reconstructed row.</param>
    /// <param name="bytesPerPixel">Input bytes per pixel.</param>
    /// <param name="filter">PNG filter code.</param>
    private static void Unfilter(Span<byte> row, ReadOnlySpan<byte> previous, int bytesPerPixel, int filter)
    {
        for (int i = 0; i < row.Length; i++)
        {
            int left = i >= bytesPerPixel ? row[i - bytesPerPixel] : 0;
            int up = previous[i];
            int upperLeft = i >= bytesPerPixel ? previous[i - bytesPerPixel] : 0;
            int prediction = filter switch
            {
                0 => 0,
                1 => left,
                UpFilter => up,
                AverageFilter => (left + up) / GrayAlphaChannels,
                _ => Paeth(left, up, upperLeft),
            };
            row[i] = unchecked((byte)(row[i] + prediction));
        }
    }

    /// <summary>Chooses the Paeth predictor from the neighboring samples.</summary>
    /// <param name="left">Sample to the left.</param>
    /// <param name="up">Sample above.</param>
    /// <param name="upperLeft">Sample above and to the left.</param>
    /// <returns>The selected predictor.</returns>
    private static int Paeth(int left, int up, int upperLeft)
    {
        int estimate = left + up - upperLeft;
        int leftDistance = Math.Abs(estimate - left);
        int upDistance = Math.Abs(estimate - up);
        int upperLeftDistance = Math.Abs(estimate - upperLeft);
        if (leftDistance <= upDistance && leftDistance <= upperLeftDistance)
        {
            return left;
        }

        return upDistance <= upperLeftDistance ? up : upperLeft;
    }

    /// <summary>Writes one pixel in little-endian channel order.</summary>
    /// <param name="source">Input pixel in PNG byte order.</param>
    /// <param name="target">Output pixel buffer.</param>
    /// <param name="colorType">PNG color type.</param>
    /// <param name="key">Optional transparency key.</param>
    private static void WritePixel(ReadOnlySpan<byte> source, Span<byte> target, int colorType, byte[]? key)
    {
        if (colorType == Grayscale && key is null)
        {
            target[0] = source[1];
            target[1] = source[0];
            return;
        }

        WriteColorPixel(source, target, colorType, key);
    }

    /// <summary>Writes RGB or RGBA channel words in little-endian order.</summary>
    /// <param name="source">The PNG pixel.</param>
    /// <param name="target">The output pixel.</param>
    /// <param name="colorType">The PNG color type.</param>
    /// <param name="key">The optional transparency key.</param>
    private static void WriteColorPixel(ReadOnlySpan<byte> source, Span<byte> target, int colorType, byte[]? key)
    {
        bool gray = colorType is Grayscale or GrayscaleAlpha;
        for (int channel = 0; channel < ColorChannels; channel++)
        {
            int inputOffset = gray ? 0 : channel * sizeof(ushort);
            target[channel * sizeof(ushort)] = source[inputOffset + 1];
            target[(channel * sizeof(ushort)) + 1] = source[inputOffset];
        }

        const int targetAlpha = ColorChannels * sizeof(ushort);
        if (colorType is GrayscaleAlpha or TruecolorAlpha)
        {
            int alphaOffset = gray ? sizeof(ushort) : targetAlpha;
            target[targetAlpha] = source[alphaOffset + 1];
            target[targetAlpha + 1] = source[alphaOffset];
        }
        else if (key is not null)
        {
            byte alpha = source[..key.Length].SequenceEqual(key) ? (byte)0 : byte.MaxValue;
            target[targetAlpha] = alpha;
            target[targetAlpha + 1] = alpha;
        }
    }
}

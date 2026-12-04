// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using RPF.Presentation.Native;

namespace RPF.Media.Tests;

/// <summary>Tests the Direct3D back buffer of <see cref="D3DImage"/> and <see cref="CursorInteropHelper"/> with fake native services.</summary>
[NotInParallel(nameof(InteropNative))]
public sealed class InteropD3DAndCursorTests
{
    /// <summary>The bytes in one pixel.</summary>
    private const int Pixel = 4;

    /// <summary>The bits of a pixel that has alpha.</summary>
    private const int Bits32 = 32;

    /// <summary>The side of the larger test surfaces in pixels.</summary>
    private const int Side = 2;

    /// <summary>The bytes in a row of the larger test surfaces.</summary>
    private const int RowBytes = Side * Pixel;

    /// <summary>The value that the surface of the first test is filled with.</summary>
    private const byte SevenFill = 7;

    /// <summary>The value that the surface of the clone test is filled with.</summary>
    private const byte NineFill = 9;

    /// <summary>The offset of the first pixel of the second column in the copy.</summary>
    private const int SecondColumn = Pixel;

    /// <summary>The offset of the first pixel of the second row in the copy, in the second column.</summary>
    private const int SecondRowSecondColumn = RowBytes + Pixel;

    /// <summary>A resource type that does not exist.</summary>
    private const int BadResourceType = 5;

    /// <summary>A pixel format that no converter supports.</summary>
    private const int UnknownFormat = 99;

    /// <summary>The alpha bits of the ten bit test pixel.</summary>
    private const uint TenBitAlpha = 3U << 30;

    /// <summary>The red bits of the ten bit test pixel.</summary>
    private const uint TenBitRed = 1023U << 20;

    /// <summary>The blue bits of the ten bit test pixel.</summary>
    private const uint TenBitBlue = 512U;

    /// <summary>The offset of the cursor type in a cursor file.</summary>
    private const int TypeOffset = 2;

    /// <summary>The offset of the image count in a cursor file.</summary>
    private const int CountOffset = 4;

    /// <summary>The offset of the width byte of the first entry.</summary>
    private const int EntryWidthOffset = 6;

    /// <summary>The offset of the height byte of the first entry.</summary>
    private const int EntryHeightOffset = 7;

    /// <summary>The offset of the horizontal hot spot of the first entry.</summary>
    private const int HotspotXOffset = 10;

    /// <summary>The offset of the vertical hot spot of the first entry.</summary>
    private const int HotspotYOffset = 12;

    /// <summary>The offset of the bitmap header of the first image.</summary>
    private const int ImageOffset = 22;

    /// <summary>The bytes in the bitmap header.</summary>
    private const int BitmapHeaderSize = 40;

    /// <summary>The offset of the width in the bitmap header.</summary>
    private const int HeaderWidthOffset = 4;

    /// <summary>The offset of the height in the bitmap header.</summary>
    private const int HeaderHeightOffset = 8;

    /// <summary>The bytes of colour in the cursor of the encoder test.</summary>
    private const int ColorBytes = 8;

    /// <summary>The mask byte of the encoder test, which hides the second pixel only.</summary>
    private const byte MaskOfSecondPixel = 0x40;

    /// <summary>The type value of a cursor file.</summary>
    private const ushort CursorType = 2;

    /// <summary>The height that the encoded bitmap header holds, which counts the colour and the mask.</summary>
    private const int EncodedHeight = 2;

    /// <summary>The address that stands for a surface.</summary>
    private static readonly IntPtr Surface = new(0x700);

    /// <summary>The address that stands for a second surface.</summary>
    private static readonly IntPtr SecondSurface = new(0x701);

    /// <summary>The handle of the colour bitmap of a cursor.</summary>
    private static readonly IntPtr ColorHandle = new(0x10);

    /// <summary>The handle of the mask bitmap of a cursor.</summary>
    private static readonly IntPtr MaskHandle = new(0x11);

    /// <summary>The value of the handle of a cursor.</summary>
    private static readonly IntPtr CursorValue = new(0x20);

    /// <summary>The value of a handle that no fake knows.</summary>
    private static readonly IntPtr UnknownValue = new(0x99);

    /// <summary>A surface of 2 by 2 pixels keeps the pixels of a dirty rectangle after Unlock and raises Changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnlockReadsTheDirtyRectangle()
    {
        var buffer = new FakeBackBuffer(Side, Side, true);
        using var restore = Use(new FakeFactory(buffer));
        var image = new D3DImage();
        var changed = 0;
        image.Changed += (_, _) => changed++;
        var dirty = new Int32Rect(1, 0, 1, Side);

        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface);
        buffer.Fill = SevenFill;
        image.AddDirtyRect(dirty);
        image.Unlock();
        var source = image.CopyBackBuffer()!;
        var pixels = new byte[RowBytes * Side];
        source.CopyPixels(pixels, RowBytes, 0);

        await Assert.That(changed).IsGreaterThan(0);
        await Assert.That(buffer.Reads).IsEqualTo(1);
        await Assert.That(buffer.LastRect).IsEqualTo(dirty);
        await Assert.That(pixels[0]).IsEqualTo((byte)0);
        await Assert.That(pixels[SecondColumn]).IsEqualTo(SevenFill);
        await Assert.That(pixels[SecondRowSecondColumn]).IsEqualTo(SevenFill);
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(image.PixelWidth).IsEqualTo(Side);
    }

    /// <summary>A surface without alpha gives an opaque BGR32 copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurfaceWithoutAlphaIsBgr32()
    {
        using var restore = Use(new FakeFactory(new FakeBackBuffer(1, 1, false)));
        var image = new D3DImage();
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface);
        image.Unlock();

        await Assert.That(image.CopyBackBuffer()!.Format).IsEqualTo(PixelFormats.Bgr32);
    }

    /// <summary>Setting a zero back buffer releases the surface, and so does replacing it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroBackBufferReleasesTheSurface()
    {
        var first = new FakeBackBuffer(1, 1, true);
        var second = new FakeBackBuffer(1, 1, true);
        using var restore = Use(new FakeFactory(first, second));
        var image = new D3DImage();
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface);
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, SecondSurface);
        var replaced = first.Disposed;
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, IntPtr.Zero);
        image.Unlock();

        await Assert.That(replaced).IsTrue();
        await Assert.That(second.Disposed).IsTrue();
        await Assert.That(image.CopyBackBuffer()).IsNull();
    }

    /// <summary>A lost device clears IsFrontBufferAvailable and raises its event, and the surface is released unless software fallback is on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LostDeviceReleasesTheSurfaceWithoutFallback()
    {
        var buffer = new FakeBackBuffer(1, 1, true);
        using var restore = Use(new FakeFactory(buffer));
        var image = new D3DImage();
        var events = 0;
        image.IsFrontBufferAvailableChanged += (_, _) => events++;
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface, false);
        buffer.Available = false;
        image.AddDirtyRect(new(0, 0, 1, 1));
        image.Unlock();

        await Assert.That(image.IsFrontBufferAvailable).IsFalse();
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(buffer.Disposed).IsTrue();
    }

    /// <summary>With software fallback the surface stays after the device is lost.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LostDeviceKeepsTheSurfaceWithFallback()
    {
        var buffer = new FakeBackBuffer(1, 1, true);
        using var restore = Use(new FakeFactory(buffer));
        var image = new D3DImage();
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface, true);
        buffer.Available = false;
        image.AddDirtyRect(new(0, 0, 1, 1));
        image.Unlock();

        await Assert.That(image.IsFrontBufferAvailable).IsFalse();
        await Assert.That(buffer.Disposed).IsFalse();
        await Assert.That(image.CopyBackBuffer()).IsNotNull();
    }

    /// <summary>The members validate their state and arguments in the order of the framework.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MembersValidateArguments()
    {
        using var restore = Use(new FakeFactory(new FakeBackBuffer(Side, Side, true)));
        var image = new D3DImage();
        var inside = new Int32Rect(0, 0, 1, 1);
        var outside = new Int32Rect(1, 1, Side, Side);
        var negative = new Int32Rect(-1, 0, 1, 1);

        await Assert.That(() => image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface)).Throws<InvalidOperationException>();
        await Assert.That(() => image.Unlock()).Throws<InvalidOperationException>();
        await Assert.That(() => image.AddDirtyRect(inside)).Throws<InvalidOperationException>();
        image.Lock();
        await Assert.That(() => image.SetBackBuffer((D3DResourceType)BadResourceType, Surface)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => image.AddDirtyRect(inside)).Throws<InvalidOperationException>();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface);
        await Assert.That(() => image.AddDirtyRect(outside)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => image.AddDirtyRect(negative)).Throws<ArgumentOutOfRangeException>();
        image.Unlock();
    }

    /// <summary>Without Direct3D, which is every platform but Windows, a surface is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurfaceIsNotSupportedOnLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var restore = Use(null);
        var image = new D3DImage();
        image.Lock();

        await Assert.That(() => image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface)).Throws<PlatformNotSupportedException>();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, IntPtr.Zero);
        image.Unlock();
    }

    /// <summary>A clone shows the same pixels and keeps the surface alive on its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneCopiesThePixels()
    {
        var first = new FakeBackBuffer(1, 1, true) { Fill = NineFill };
        using var restore = Use(new FakeFactory(first, new FakeBackBuffer(1, 1, true)));
        var image = new D3DImage();
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, Surface);
        image.AddDirtyRect(new(0, 0, 1, 1));
        image.Unlock();
        var clone = image.Clone();
        var pixels = new byte[Pixel];
        clone.CopyBackBuffer()!.CopyPixels(pixels, Pixel, 0);

        await Assert.That(pixels[0]).IsEqualTo(NineFill);
    }

    /// <summary>The ten bit format is reduced to eight bits and the others are copied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PixelConverterReducesTenBitPixels()
    {
        var source = new byte[Pixel];
        byte[] plainSource = [1, 2, 3, 4];
        byte[] expectedTenBit = [128, 0, 255, 255];
        var rect = new Int32Rect(0, 0, 1, 1);

        // Alpha 3 (two bits), red 1023, green 0, blue 512.
        BinaryPrimitives.WriteUInt32LittleEndian(source, TenBitAlpha | TenBitRed | TenBitBlue);
        var destination = new byte[Pixel];
        D3DPixelConverter.CopyRows(D3DPixelConverter.A2R10G10B10, source, Pixel, rect, destination, 1);
        var plain = new byte[Pixel];
        D3DPixelConverter.CopyRows(D3DPixelConverter.X8R8G8B8, plainSource, Pixel, rect, plain, 1);

        await Assert.That(destination.SequenceEqual(expectedTenBit)).IsTrue();
        await Assert.That(plain.SequenceEqual(plainSource)).IsTrue();
        await Assert.That(D3DPixelConverter.IsSupported(D3DPixelConverter.A8R8G8B8)).IsTrue();
        await Assert.That(D3DPixelConverter.IsSupported(UnknownFormat)).IsFalse();
        await Assert.That(D3DPixelConverter.HasAlpha(D3DPixelConverter.X8R8G8B8)).IsFalse();
    }

    /// <summary>The encoder writes a 32 bit cursor file with the hot spot in the directory entry and a mask for transparent pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncoderWritesACursorFile()
    {
        byte[] pixels = [1, 2, 3, 255, 4, 5, 6, 0];
        var empty = new byte[Pixel];

        var file = CursorFileEncoder.Encode(Side, 1, pixels, 1, 0);

        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(TypeOffset))).IsEqualTo(CursorType);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(CountOffset))).IsEqualTo((ushort)1);
        await Assert.That(file[EntryWidthOffset]).IsEqualTo((byte)Side);
        await Assert.That(file[EntryHeightOffset]).IsEqualTo((byte)1);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(HotspotXOffset))).IsEqualTo((ushort)1);
        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(HotspotYOffset))).IsEqualTo((ushort)0);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(ImageOffset + HeaderWidthOffset))).IsEqualTo(Side);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(ImageOffset + HeaderHeightOffset))).IsEqualTo(EncodedHeight);
        await Assert.That(file[ImageOffset + BitmapHeaderSize + ColorBytes]).IsEqualTo(MaskOfSecondPixel);
        await Assert.That(() => CursorFileEncoder.Encode(Side, 1, empty, 0, 0)).Throws<ArgumentException>();
    }

    /// <summary>A native cursor becomes a cursor that keeps its handle until it is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorKeepsItsHandleUntilDisposed()
    {
        using var fake = new InteropNativeFake();
        InteropNative.Current = fake;
        try
        {
            byte[] color = [1, 2, 3, 255];
            byte[] mask = [0, 0, 0, 0];
            fake.AddBitmap(ColorHandle, 1, 1, Bits32, color);
            fake.AddBitmap(MaskHandle, 1, 1, 1, mask);
            var handle = new FakeHandle(CursorValue);
            fake.AddCursor(handle, new(ColorHandle, MaskHandle, false, 0, 0));

            var cursor = CursorInteropHelper.Create(handle);
            var closedEarly = handle.IsClosed;
            cursor.Dispose();

            await Assert.That(cursor).IsNotNull();
            await Assert.That(closedEarly).IsFalse();
            await Assert.That(handle.IsClosed).IsTrue();
        }
        finally
        {
            InteropNative.Current = null!;
        }
    }

    /// <summary>A null handle is rejected, an invalid one hides the pointer, and one that is no cursor is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorHelperValidatesTheHandle()
    {
        using var fake = new InteropNativeFake();
        InteropNative.Current = fake;
        try
        {
            var none = CursorInteropHelper.Create(new FakeHandle(IntPtr.Zero));
            var unknown = new FakeHandle(UnknownValue);

            await Assert.That(static () => CursorInteropHelper.Create(null!)).Throws<ArgumentNullException>();
            await Assert.That(none).IsEqualTo(Cursors.None);
            await Assert.That(() => CursorInteropHelper.Create(unknown)).Throws<ArgumentException>();
        }
        finally
        {
            InteropNative.Current = null!;
        }
    }

    /// <summary>A native cursor handle has no meaning on Linux, so the helper reports it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorHandlesAreNotSupportedOnLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        InteropNative.Current = null!;
        var handle = new FakeHandle(new IntPtr(1));

        await Assert.That(() => CursorInteropHelper.Create(handle)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Installs a factory.</summary>
    /// <param name="factory">The factory, or null for the system one.</param>
    /// <returns>A scope that restores the system factory.</returns>
    private static Restore Use(ID3DBackBufferFactory? factory)
    {
        D3DBackBuffers.Factory = factory!;
        return default;
    }

    /// <summary>Restores the system factory.</summary>
    private readonly struct Restore : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => D3DBackBuffers.Factory = null!;
    }

    /// <summary>A handle whose release does nothing.</summary>
    private sealed class FakeHandle : SafeHandle
    {
        /// <summary>Initializes a new instance of the <see cref="FakeHandle"/> class.</summary>
        /// <param name="value">The handle value.</param>
        internal FakeHandle(IntPtr value)
            : base(IntPtr.Zero, true) => SetHandle(value);

        /// <inheritdoc />
        public override bool IsInvalid => handle == IntPtr.Zero;

        /// <inheritdoc />
        protected override bool ReleaseHandle() => true;
    }

    /// <summary>A factory that hands out prepared surfaces in order.</summary>
    /// <param name="buffers">The surfaces.</param>
    private sealed class FakeFactory(params FakeBackBuffer[] buffers) : ID3DBackBufferFactory
    {
        /// <summary>The next surface.</summary>
        private int _next;

        /// <inheritdoc />
        public ID3DBackBuffer Open(IntPtr surface)
        {
            var buffer = buffers[_next];
            _next++;
            return buffer;
        }
    }

    /// <summary>A surface of constant colour that tests can lose.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="hasAlpha">Whether the surface has alpha.</param>
    private sealed class FakeBackBuffer(int width, int height, bool hasAlpha) : ID3DBackBuffer
    {
        /// <inheritdoc />
        public int Width => width;

        /// <inheritdoc />
        public int Height => height;

        /// <inheritdoc />
        public bool HasAlpha => hasAlpha;

        /// <inheritdoc />
        public bool IsDeviceAvailable => Available;

        /// <summary>Gets or sets the value of the pixels that are read.</summary>
        internal byte Fill { get; set; }

        /// <summary>Gets or sets a value indicating whether the device is available.</summary>
        internal bool Available { get; set; } = true;

        /// <summary>Gets the number of reads.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets the last rectangle that was read.</summary>
        internal Int32Rect LastRect { get; private set; }

        /// <summary>Gets a value indicating whether the surface was released.</summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc />
        public bool TryRead(Int32Rect rect, byte[] bgra)
        {
            Reads++;
            LastRect = rect;
            for (var y = rect.Y; y < rect.Y + rect.Height; y++)
            {
                for (var x = rect.X; x < rect.X + rect.Width; x++)
                {
                    bgra.AsSpan(((y * width) + x) * Pixel, Pixel).Fill(Fill);
                }
            }

            return true;
        }

        /// <inheritdoc />
        public void Dispose() => Disposed = true;
    }
}

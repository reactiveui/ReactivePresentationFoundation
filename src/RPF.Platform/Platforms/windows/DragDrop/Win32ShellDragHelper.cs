// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The shell's drag and drop helper object (<c>CLSID_DragDropHelper</c>), called through its function table.</summary>
internal sealed unsafe class Win32ShellDragHelper : IShellDragHelper
{
    /// <summary>The <c>CLSCTX_INPROC_SERVER</c> context.</summary>
    private const uint InProcessServer = 1;

    /// <summary>The <c>CLR_NONE</c> colour, which states that the bitmap has alpha and no colour key.</summary>
    private const uint NoColorKey = 0xFFFFFFFF;

    /// <summary>The bits in one pixel of the drag image.</summary>
    private const ushort BitsPerPixel = 32;

    /// <summary>The interface pointer of the helper, or zero once disposed.</summary>
    private nint _helper;

    /// <summary>Initializes a new instance of the <see cref="Win32ShellDragHelper"/> class.</summary>
    /// <param name="helper">The interface pointer, which this instance releases.</param>
    private Win32ShellDragHelper(nint helper) => _helper = helper;

    /// <inheritdoc/>
    public bool InitializeSource(in DragImageRecord image, nint dataObject)
    {
        if (_helper == 0)
        {
            return false;
        }

        var bitmap = CreateBitmap(image);
        if (bitmap == 0)
        {
            return false;
        }

        ShellDragImage native = new()
        {
            Width = image.Width,
            Height = image.Height,
            OffsetX = image.OffsetX,
            OffsetY = image.OffsetY,
            Bitmap = bitmap,
            ColorKey = NoColorKey,
        };
        if (!OleConstants.Failed(ComClient.InitializeFromBitmap(_helper, &native, dataObject)))
        {
            return true;
        }

        _ = UnsafeNativeMethods.DeleteObject(bitmap);
        return false;
    }

    /// <inheritdoc/>
    public void TargetEnter(nint window, nint dataObject, PointL point, uint effect)
    {
        if (_helper != 0)
        {
            _ = ComClient.HelperDragEnter(_helper, window, dataObject, &point, effect);
        }
    }

    /// <inheritdoc/>
    public void TargetOver(PointL point, uint effect)
    {
        if (_helper != 0)
        {
            _ = ComClient.HelperDragOver(_helper, &point, effect);
        }
    }

    /// <inheritdoc/>
    public void TargetLeave()
    {
        if (_helper != 0)
        {
            _ = ComClient.HelperDragLeave(_helper);
        }
    }

    /// <inheritdoc/>
    public void TargetDrop(nint dataObject, PointL point, uint effect)
    {
        if (_helper != 0)
        {
            _ = ComClient.HelperDrop(_helper, dataObject, &point, effect);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        var helper = _helper;
        _helper = 0;
        if (helper != 0)
        {
            _ = ComClient.Release(helper);
        }
    }

    /// <summary>Creates the helper of a drag that this process starts.</summary>
    /// <returns>The helper, or null when the shell does not provide one.</returns>
    internal static Win32ShellDragHelper? CreateForSource() => Create(OleConstants.IDragSourceHelper);

    /// <summary>Creates the helper of a window that is a drop target.</summary>
    /// <returns>The helper, or null when the shell does not provide one.</returns>
    internal static Win32ShellDragHelper? CreateForTarget() => Create(OleConstants.IDropTargetHelper);

    /// <summary>Creates the helper object and asks for an interface.</summary>
    /// <param name="interfaceId">The interface the caller uses.</param>
    /// <returns>The helper, or null when the object cannot be created.</returns>
    private static Win32ShellDragHelper? Create(Guid interfaceId)
    {
        var classId = OleConstants.DragDropHelper;
        var result = UnsafeNativeMethods.CoCreateInstance(&classId, 0, InProcessServer, &interfaceId, out var helper);
        return OleConstants.Failed(result) || helper == 0 ? null : new(helper);
    }

    /// <summary>Creates a 32-bit bitmap with premultiplied alpha from the pixels of an image.</summary>
    /// <param name="image">The image.</param>
    /// <returns>The <c>HBITMAP</c>, or zero.</returns>
    private static nint CreateBitmap(in DragImageRecord image)
    {
        BitmapInfoHeader header = new()
        {
            Size = (uint)sizeof(BitmapInfoHeader),
            Width = image.Width,
            Height = -image.Height,
            Planes = 1,
            BitCount = BitsPerPixel,
            Compression = Win32.BiRgb,
        };
        var bitmap = UnsafeNativeMethods.CreateDIBSection(0, &header, Win32.DibRgbColors, out var bits, 0, 0);
        if (bitmap == 0 || bits == 0)
        {
            return 0;
        }

        image.Pixels.CopyTo(new Span<byte>((void*)bits, image.Pixels.Length));
        return bitmap;
    }
}

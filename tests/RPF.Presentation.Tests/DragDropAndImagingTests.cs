// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the drag-and-drop events and handlers, the bitmap palette's copy and limits, and the imaging interop that this platform does not support.</summary>
public sealed class DragDropAndImagingTests
{
    /// <summary>The most colors a bitmap palette holds.</summary>
    private const int MaxColorCount = 256;

    /// <summary>The number of colors the palette checks use.</summary>
    private const int CopyColorCount = 2;

    /// <summary>The number of drag enter events a handler receives while it is attached.</summary>
    private const int RaiseCount = 1;

    /// <summary>The number of drag enter events raised before and after the handler is removed.</summary>
    private const int ExpectedRaiseCount = 2;

    /// <summary>The stride of the memory section check.</summary>
    private const int Stride = 4;

    /// <summary>The drag enter event is registered with its name and the bubbling strategy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragEventsAreRegisteredWithTheirRouting()
    {
        await Assert.That(DragDrop.DragEnterEvent.Name).IsEqualTo("DragEnter");
        await Assert.That(DragDrop.DragEnterEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(DragDrop.PreviewDragEnterEvent.Name).IsEqualTo("PreviewDragEnter");
        await Assert.That(DragDrop.PreviewDragEnterEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Tunnel);
    }

    /// <summary>A drag handler receives its event while it is attached, and stops receiving it once it is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragHandlerReceivesTheEventUntilRemoved()
    {
        var element = new Border();
        var raised = 0;
        DragEventHandler handler = (_, _) => raised++;

        DragDrop.AddDragEnterHandler(element, handler);
        element.RaiseEvent(CreateDragEventArgs(DragDrop.DragEnterEvent));
        await Assert.That(raised).IsEqualTo(RaiseCount);

        DragDrop.RemoveDragEnterHandler(element, handler);
        element.RaiseEvent(CreateDragEventArgs(DragDrop.DragEnterEvent));
        await Assert.That(raised).IsEqualTo(ExpectedRaiseCount - RaiseCount);
    }

    /// <summary>Drag handlers reject a null element or handler, and an element that is not an input element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragHandlersRejectInvalidArguments()
    {
        var element = new Border();
        var plain = new DependencyObject();
        DragEventHandler handler = static (_, _) => { };
        await Assert.That(() => DragDrop.AddDragEnterHandler(null!, handler)).Throws<ArgumentNullException>();
        await Assert.That(() => DragDrop.AddDragEnterHandler(element, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => DragDrop.AddDragEnterHandler(plain, handler)).Throws<ArgumentException>();
    }

    /// <summary>A drag operation ends at once with no effect, and it rejects a null source or data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragOperationEndsWithNoEffect()
    {
        var source = new Border();
        var effect = DragDrop.DoDragDrop(source, "data", DragDropEffects.Copy);
        await Assert.That(effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(static () => DragDrop.DoDragDrop(null!, "data", DragDropEffects.Copy)).Throws<ArgumentNullException>();
        await Assert.That(() => DragDrop.DoDragDrop(source, null!, DragDropEffects.Copy)).Throws<ArgumentNullException>();
    }

    /// <summary>A bitmap palette keeps a copy of its colors, which cannot be changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapPaletteKeepsACopyOfItsColors()
    {
        var colors = new List<Color> { Colors.Red, Colors.Blue };
        var palette = new BitmapPalette(colors);
        colors.Add(Colors.Green);

        await Assert.That(palette.Colors.Count).IsEqualTo(CopyColorCount);
        await Assert.That(palette.Colors[0]).IsEqualTo(Colors.Red);
        await Assert.That(((ICollection<Color>)palette.Colors).IsReadOnly).IsTrue();
    }

    /// <summary>A bitmap palette needs from one to 256 colors, and rejects a null list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapPaletteLimitsItsColorCount()
    {
        var tooMany = new Color[MaxColorCount + 1];
        await Assert.That(static () => new BitmapPalette([])).Throws<InvalidOperationException>();
        await Assert.That(() => new BitmapPalette(tooMany)).Throws<InvalidOperationException>();
        await Assert.That(static () => new BitmapPalette(null!)).Throws<ArgumentNullException>();

        var full = new BitmapPalette(new Color[MaxColorCount]);
        await Assert.That(full.Colors.Count).IsEqualTo(MaxColorCount);
    }

    /// <summary>A palette cannot be read from bitmap pixels, and a null bitmap is rejected first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapPaletteFromPixelsIsRejected()
    {
        await Assert.That(static () => new BitmapPalette(null!, CopyColorCount)).Throws<ArgumentNullException>();
    }

    /// <summary>A zero handle is rejected before the platform is asked, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeImagingRejectsZeroHandles()
    {
        var sizeOptions = BitmapSizeOptions.FromEmptyOptions();
        await Assert.That(() => Imaging.CreateBitmapSourceFromHBitmap(IntPtr.Zero, IntPtr.Zero, default, sizeOptions)).Throws<ArgumentNullException>();
        await Assert.That(() => Imaging.CreateBitmapSourceFromHIcon(IntPtr.Zero, default, sizeOptions)).Throws<ArgumentNullException>();
        await Assert.That(static () => Imaging.CreateBitmapSourceFromMemorySection(IntPtr.Zero, 1, 1, PixelFormats.Bgr32, Stride, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>An interop bitmap without pixels accepts invalidation, rejects a dirty rectangle larger than itself and clones to another interop bitmap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InteropBitmapAcceptsInvalidation()
    {
        var constructor = typeof(InteropBitmap).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, Type.EmptyTypes);
        var bitmap = (InteropBitmap)constructor!.Invoke([]);

        bitmap.Invalidate();
        bitmap.Invalidate(new Int32Rect(0, 0, 0, 0));
        await Assert.That(() => bitmap.Invalidate(new Int32Rect(0, 0, 1, 1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(bitmap.Clone() is InteropBitmap).IsTrue();
    }

    /// <summary>Creates a drag event for a routed event, through the internal constructor of the drag event data.</summary>
    /// <param name="routedEvent">The drag event to raise.</param>
    /// <returns>The drag event data.</returns>
    private static DragEventArgs CreateDragEventArgs(RoutedEvent routedEvent)
    {
        var constructor = typeof(DragEventArgs).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            [typeof(IDataObject), typeof(DragDropKeyStates), typeof(DragDropEffects)]);
        var args = (DragEventArgs)constructor!.Invoke([null, DragDropKeyStates.None, DragDropEffects.None]);
        args.RoutedEvent = routedEvent;
        return args;
    }
}

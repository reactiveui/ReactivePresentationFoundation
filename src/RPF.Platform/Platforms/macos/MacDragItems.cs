// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Builds the <c>NSDraggingItem</c> values of a drag from the plan of its pasteboard.</summary>
internal static class MacDragItems
{
    /// <summary>The width and height of the image that follows the pointer, in points.</summary>
    private const double ImageSize = 32;

    /// <summary>The divisor that centres the image on the pointer.</summary>
    private const double Centre = 2;

    /// <summary>The name of the image that stands for dragged data that is not a file.</summary>
    private const string DataImageName = "NSMultipleDocuments";

    /// <summary>Creates the items of a drag: one item with the data of the plan, and one file URL item for each file.</summary>
    /// <param name="plan">The plan of the pasteboard.</param>
    /// <param name="origin">The position of the pointer in the coordinates of the view that starts the drag.</param>
    /// <returns>The items.</returns>
    internal static NSDraggingItem[] Create(MacDragPlan plan, CGPoint origin)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var data = new NSPasteboardItem();
        foreach (var (type, bytes) in plan.Entries)
        {
            _ = data.SetDataForType(NSData.FromArray(bytes), type);
        }

        var items = new NSDraggingItem[plan.Files.Count + 1];
        items[0] = Item(data, origin, NSImage.ImageNamed(DataImageName));
        for (var index = 0; index < plan.Files.Count; index++)
        {
            var path = plan.Files[index];
            items[index + 1] = Item(NSUrl.FromFilename(path), origin, NSWorkspace.SharedWorkspace.IconForFile(path));
        }

        return items;
    }

    /// <summary>Creates one dragging item.</summary>
    /// <param name="content">The pasteboard writer of the item.</param>
    /// <param name="origin">The position of the pointer.</param>
    /// <param name="image">The image of the item, or null for none.</param>
    /// <returns>The item.</returns>
    private static NSDraggingItem Item(INSPasteboardWriting content, CGPoint origin, NSImage? image)
    {
        var item = new NSDraggingItem(content);
        item.SetDraggingFrame(new(origin.X - (ImageSize / Centre), origin.Y - (ImageSize / Centre), ImageSize, ImageSize), image ?? new NSImage());
        return item;
    }
}

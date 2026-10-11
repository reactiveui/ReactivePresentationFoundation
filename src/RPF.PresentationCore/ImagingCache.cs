// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/ImagingCache.cs.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the images that were decoded from a URI, weakly, so that a second image of the same URI shares the decoded data.</summary>
internal static class ImagingCache
{
    /// <summary>The number of entries that triggers the removal of the entries whose image was collected.</summary>
    private const int MaximumSize = 300;

    /// <summary>Protects the table.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The images by URI.</summary>
    private static readonly Dictionary<Uri, WeakReference<BitmapImage>> Images = [];

    /// <summary>Adds an image unless the URI has an entry already or the table is full of live entries.</summary>
    /// <param name="uri">The URI the image was decoded from.</param>
    /// <param name="image">The image.</param>
    internal static void AddToImageCache(Uri uri, BitmapImage image)
    {
        lock (Gate)
        {
            if (Images.ContainsKey(uri))
            {
                return;
            }

            if (Images.Count >= MaximumSize)
            {
                RemoveCollected();
            }

            if (Images.Count >= MaximumSize)
            {
                return;
            }

            Images[uri] = new(image);
        }
    }

    /// <summary>Removes the entry of a URI.</summary>
    /// <param name="uri">The URI.</param>
    internal static void RemoveFromImageCache(Uri uri)
    {
        lock (Gate)
        {
            _ = Images.Remove(uri);
        }
    }

    /// <summary>Looks up the live image of a URI and drops the entry when the image was collected.</summary>
    /// <param name="uri">The URI.</param>
    /// <returns>The image, or null.</returns>
    internal static BitmapImage? CheckImageCache(Uri uri)
    {
        lock (Gate)
        {
            if (!Images.TryGetValue(uri, out var reference))
            {
                return null;
            }

            if (reference.TryGetTarget(out var image))
            {
                return image;
            }

            _ = Images.Remove(uri);
            return null;
        }
    }

    /// <summary>Removes the entries whose image was collected.</summary>
    private static void RemoveCollected()
    {
        List<Uri> collected = [];
        foreach (var entry in Images)
        {
            if (!entry.Value.TryGetTarget(out _))
            {
                collected.Add(entry.Key);
            }
        }

        foreach (var uri in collected)
        {
            _ = Images.Remove(uri);
        }
    }
}
